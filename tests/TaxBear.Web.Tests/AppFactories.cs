using System.Collections.Concurrent;
using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TaxBear.Data;
using TaxBear.Tests.Shared;
using TaxBear.Web.Catalog;
using TaxBear.Web.Content;
using TaxBear.Web.Database;
using TaxBear.Web.Security;

namespace TaxBear.Web.Tests;

/// <summary>
/// Startet die App mit einer eigenen, leeren Datenbank im Test-Container (oder der angegebenen). Beim Start migriert die App wie im Container.
/// Die Verbindung ersetzt auch die User Secrets, die in Development sonst geladen würden.
/// </summary>
public class TaxBearAppFactory : WebApplicationFactory<Program>
{
    private readonly string environment;

    public TaxBearAppFactory(PostgresServer postgres, string environment, string? databaseName = null)
    {
        this.environment = environment;
        DatabaseName = databaseName ?? postgres.NewDatabase();
        ConnectionString = postgres.ConnectionStringFor(DatabaseName);
    }

    public string DatabaseName { get; }

    /// <summary>Wert für <c>ConnectionStrings:Default</c>; standardmässig die eigene Datenbank im Test-Container.</summary>
    public string ConnectionString { get; init; }

    /// <summary>
    /// Wert für <c>TAXBEAR_TRUSTED_PROXY</c> (Task 6.1); standardmässig leer, auch wenn die Umgebung des Rechners ihn setzt.
    /// </summary>
    public string TrustedProxy { get; init; } = string.Empty;

    /// <summary>Startet die App, falls sie noch nicht läuft; dabei migriert sie die Datenbank.</summary>
    public void Start() => _ = Services;

    /// <summary>Ein eigener Kontext auf die Datenbank der App, für Prüfungen im Test.</summary>
    public TaxBearDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<TaxBearDbContext>().UseNpgsql(ConnectionString).Options);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", ConnectionString);
        builder.UseSetting(ProxySetup.TrustedProxySetting, TrustedProxy);
    }
}

/// <summary>Die App wie im Container. Ohne Angabe startet WebApplicationFactory in Development.</summary>
public sealed class ProductionAppFactory(PostgresServer postgres) : TaxBearAppFactory(postgres, Environments.Production);

/// <summary>Die App wie bei <c>dotnet run</c> auf dem Entwicklungsrechner.</summary>
public sealed class DevelopmentAppFactory(PostgresServer postgres) : TaxBearAppFactory(postgres, Environments.Development);

/// <summary>
/// Die App wie im Container mit einem festen Wert für <c>TAXBEAR_SHOW_UNVERIFIED</c> (leer heisst nicht gesetzt). Mit
/// <paramref name="catalogDirectory"/> lädt sie den erfundenen Testkatalog statt des Katalogs im Repository; heute ist
/// für sie dann <see cref="CatalogFixture.Today"/>, damit die erfundenen Abrufdaten nicht in der Zukunft liegen.
/// </summary>
internal sealed class CatalogAppFactory(PostgresServer postgres, string showUnverified, string? catalogDirectory = null)
    : TaxBearAppFactory(postgres, Environments.Production)
{
    /// <summary>Meldungen der App, z. B. die Warnung bei <c>TAXBEAR_SHOW_UNVERIFIED=true</c>.</summary>
    public LogCollector Logs { get; } = new();

    /// <summary>
    /// Angaben zum Betreiber nach Einstellung (Task 5.1); was fehlt, ist leer, auch wenn die Umgebung des Rechners es setzt.
    /// </summary>
    public IReadOnlyDictionary<string, string> Operator { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Weitere Dienste für den Test, z. B. kleinere Grenzen des Rate-Limitings (Task 5.2).</summary>
    public Action<IServiceCollection>? TestServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(CatalogSetup.ShowUnverifiedSetting, showUnverified);
        foreach (var setting in (string[])[OperatorInfo.NameSetting, OperatorInfo.AddressSetting, OperatorInfo.EmailSetting])
        {
            builder.UseSetting(setting, Operator.GetValueOrDefault(setting, string.Empty));
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILoggerProvider>(Logs);

            // Als erster Startup-Filter, damit die Adresse auch für die Middleware anderer Filter gilt, z. B. die Forwarded
            // Headers, die ASP.NET Core bei ASPNETCORE_FORWARDEDHEADERS_ENABLED=true vor die App setzt (Task 6.1).
            services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter, ClientAddressFilter>());
            if (catalogDirectory is not null)
            {
                services.Configure<CatalogOptions>(options => options.Directory = catalogDirectory);
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(CatalogFixture.Today));
            }

            TestServices?.Invoke(services);
        });
    }
}

/// <summary>
/// Setzt im Test die Adresse des Clients aus dem Header <see cref="Header"/>: Der Test-Server kennt sonst keine Adresse,
/// und das Rate-Limiting zählt je Adresse (Task 5.2). Nur in den Tests, nie in der App.
/// </summary>
internal sealed class ClientAddressFilter : IStartupFilter
{
    public const string Header = "X-Test-Client";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            if (context.Request.Headers.TryGetValue(Header, out var address))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
            }

            return nextMiddleware(context);
        });
        next(app);
    };
}

/// <summary>Uhr, die immer denselben Tag zeigt (12 Uhr UTC).</summary>
internal sealed class FixedTimeProvider(DateOnly today) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
}

/// <summary>Uhr, die der Test stellt, z. B. auf die Minute vor Mitternacht in der Schweiz (Task 5.3).</summary>
internal sealed class SettableTimeProvider(DateTimeOffset now) : TimeProvider
{
    private long ticks = now.UtcTicks;

    public DateTimeOffset Now
    {
        get => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
        set => Interlocked.Exchange(ref ticks, value.UtcTicks);
    }

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Eine Meldung im Log.</summary>
internal readonly record struct LogEntry(string Category, LogLevel Level, string Message);

/// <summary>Sammelt die Meldungen der App für Prüfungen im Test.</summary>
internal sealed class LogCollector : ILoggerProvider
{
    private readonly ConcurrentQueue<LogEntry> entries = new();
    private readonly ConcurrentQueue<string> exceptions = new();

    public IReadOnlyCollection<LogEntry> Entries => entries;

    /// <summary>Die Ausnahmen zu den Meldungen als Text, so wie die Konsole sie zeigt.</summary>
    public IReadOnlyCollection<string> Exceptions => exceptions;

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, entries, exceptions);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<LogEntry> entries, ConcurrentQueue<string> exceptions) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue(new LogEntry(category, logLevel, formatter(state, exception)));
            if (exception is not null)
            {
                exceptions.Enqueue(exception.ToString());
            }
        }
    }
}
