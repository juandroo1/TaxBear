using System.Text.Json;

using TaxBear.Tests.Shared;

using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(TaxBear.E2E.StackFixture))]

// Nacheinander: Die Ladezeitmessung soll sich die CPU nicht mit anderen Tests teilen.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace TaxBear.E2E;

/// <summary>
/// Chromium für alle E2E-Tests. Die Tests laufen gegen den gestarteten Docker-Stack. Die Adresse kommt aus
/// TAXBEAR_BASE_URL oder aus WEB_HOST_PORT (Umgebung, sonst <c>.env</c>), Standard http://127.0.0.1:8080.
/// </summary>
public sealed class StackFixture : IAsyncLifetime
{
    private IPlaywright? playwright;
    private IBrowser? browser;

    public Uri BaseUrl { get; } = ResolveBaseUrl();

    public string Origin => BaseUrl.GetLeftPart(UriPartial.Authority);

    public IBrowser Browser => browser ?? throw new InvalidOperationException("Chromium ist nicht gestartet.");

    /// <summary>Die Steuerjahre, die der Stack laut <c>/api/catalog</c> anbietet; beim Start gelesen.</summary>
    public IReadOnlyList<int> OfferedTaxYears { get; private set; } = [];

    /// <summary>Ob der Stack Entwürfe und Unverifiziertes anbietet (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>).</summary>
    public bool IncludesUnverified { get; private set; }

    public async ValueTask InitializeAsync()
    {
        await EnsureStackIsRunningAsync();

        // Lädt beim ersten Lauf die Headless-Shell von Chromium ins Benutzerprofil (die Tests laufen ohne Fenster);
        // danach prüft der Aufruf nur noch.
        var exitCode = Microsoft.Playwright.Program.Main(["install", "--only-shell", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Playwright konnte Chromium nicht installieren (Exitcode {exitCode}).");
        }

        SetDefaultExpectTimeout(15_000);
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (browser is not null)
        {
            await browser.DisposeAsync();
        }

        playwright?.Dispose();
    }

    /// <summary>Pfad der Nachrichten für die Nutzungszahlen (Task 5.3).</summary>
    public const string UsagePath = "/api/stats/event";

    /// <summary>
    /// Neuer Kontext mit eigenem, leerem Cache und eigenem Speicher. Die Nachrichten für die Nutzungszahlen beantwortet
    /// der Kontext selbst mit 204, ausser mit <paramref name="interceptUsage"/> <c>false</c>: Sonst kämen von derselben
    /// Adresse mehr zusammen, als das Rate-Limiting erlaubt, und jeder Lauf erhöhte die Zähler (Entscheidungsprotokoll
    /// vom 2026-12-15, Task 5.3).
    /// </summary>
    public async Task<IBrowserContext> NewContextAsync(BrowserNewContextOptions? options = null, bool interceptUsage = true)
    {
        options ??= new BrowserNewContextOptions();
        options.BaseURL = BaseUrl.ToString();
        var context = await Browser.NewContextAsync(options);
        if (interceptUsage)
        {
            await context.RouteAsync($"**{UsagePath}", route => route.FulfillAsync(new() { Status = 204 }));
        }

        return context;
    }

    private async Task EnsureStackIsRunningAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        try
        {
            using var response = await client.GetAsync(new Uri(BaseUrl, "/health"), TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new InvalidOperationException(
                $"Der Stack ist unter {BaseUrl} nicht erreichbar. Zuerst `docker compose up -d --build` ausführen.",
                exception);
        }

        // Ohne angebotenes Steuerjahr ist der Fragebogen nicht bedienbar; dann scheitern die Tests hier mit einem klaren Grund.
        using var index = JsonDocument.Parse(await client.GetStringAsync(new Uri(BaseUrl, "/api/catalog"), TestContext.Current.CancellationToken));
        IncludesUnverified = index.RootElement.GetProperty("includesUnverified").GetBoolean();
        OfferedTaxYears = [.. index.RootElement.GetProperty("years").EnumerateArray().Select(year => year.GetProperty("taxYear").GetInt32())];
        if (OfferedTaxYears.Count == 0)
        {
            throw new InvalidOperationException(
                "Der Stack bietet kein Steuerjahr an, der Fragebogen ist deshalb nicht bedienbar. Solange kein Katalog veröffentlicht ist, "
                + "TAXBEAR_SHOW_UNVERIFIED=true in .env setzen und den Stack neu starten (README, «E2E-Tests»).");
        }
    }

    private static Uri ResolveBaseUrl()
    {
        var baseUrl = Environment.GetEnvironmentVariable("TAXBEAR_BASE_URL");
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            return new Uri(baseUrl);
        }

        var port = Environment.GetEnvironmentVariable("WEB_HOST_PORT") ?? ReadDotEnv("WEB_HOST_PORT") ?? "8080";
        return new Uri($"http://127.0.0.1:{port}");
    }

    // Liest nur den gesuchten Schlüssel aus .env; die übrigen Werte (Secrets) bleiben unberührt.
    private static string? ReadDotEnv(string key)
    {
        var path = RepositoryLayout.PathOf(".env");
        if (!File.Exists(path))
        {
            return null;
        }

        return File.ReadLines(path)
            .Select(line => line.Trim())
            .Where(line => line.StartsWith(key + "=", StringComparison.Ordinal))
            .Select(line => line[(key.Length + 1)..].Trim())
            .LastOrDefault(value => value.Length > 0);
    }
}
