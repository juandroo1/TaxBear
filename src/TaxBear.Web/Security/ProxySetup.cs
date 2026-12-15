using System.Net;
using System.Net.Sockets;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace TaxBear.Web.Security;

/// <summary>
/// Betrieb hinter Caddy (Task 6.1; Entscheidungsprotokoll vom 2026-12-15): Die App übernimmt <c>X-Forwarded-For</c> und
/// <c>X-Forwarded-Proto</c> nur von der Adresse in <c>TAXBEAR_TRUSTED_PROXY</c>, damit das Rate-Limiting je Client zählt
/// und HSTS die Verbindung über HTTPS erkennt. Ist die Einstellung leer, ignoriert sie Forwarded Headers ganz, auch von
/// localhost. HSTS gilt ein Jahr, ohne Subdomains und ohne Preload.
/// </summary>
internal static class ProxySetup
{
    /// <summary>Adresse von Caddy; <c>docker-compose.prod.yml</c> setzt sie fest, lokal bleibt sie leer.</summary>
    public const string TrustedProxySetting = "TAXBEAR_TRUSTED_PROXY";

    /// <summary>Gültigkeit von HSTS (Entscheidungsprotokoll vom 2026-12-15, Task 6.1).</summary>
    public static readonly TimeSpan HstsMaxAge = TimeSpan.FromDays(365);

    public static IServiceCollection AddTaxBearProxy(this IServiceCollection services)
    {
        // Erst beim Aufbau der Middleware gelesen, damit Tests die Einstellung über die Konfiguration setzen können.
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IConfiguration>((options, configuration) => Trust(options, TrustedProxy(configuration[TrustedProxySetting])));

        services.AddHsts(options =>
        {
            options.MaxAge = HstsMaxAge;
            options.IncludeSubDomains = false;
            options.Preload = false;
        });

        return services;
    }

    /// <summary>
    /// Als erste Middleware: Rate-Limiting und HSTS sehen danach den Client und das Schema hinter Caddy. Ein ungültiger
    /// Wert in <c>TAXBEAR_TRUSTED_PROXY</c> verhindert schon hier den Start.
    /// </summary>
    public static void UseTaxBearForwardedHeaders(this WebApplication app)
    {
        _ = app.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
        app.UseForwardedHeaders();
    }

    /// <summary>
    /// Leer heisst kein Proxy. Jeder andere Wert muss eine IP-Adresse sein, bei IPv4 mit allen vier Teilen: .NET läse
    /// «172.30.249» sonst als 172.30.0.249.
    /// </summary>
    internal static IPAddress? TrustedProxy(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        return IPAddress.TryParse(text, out var address)
            && (address.AddressFamily == AddressFamily.InterNetworkV6 || text.Count(character => character == '.') == 3)
            ? address
            : throw new InvalidOperationException($"{TrustedProxySetting} muss eine IP-Adresse sein, nicht «{value}».");
    }

    private static void Trust(ForwardedHeadersOptions options, IPAddress? proxy)
    {
        // Ohne diese Zeilen nähme die App Forwarded Headers auch von 127.0.0.1 und ::1 an; diese Adressen kennt ASP.NET
        // Core von sich aus.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        if (proxy is null)
        {
            // Ausdrücklich aus: Mit ASPNETCORE_FORWARDEDHEADERS_ENABLED=true schaltet ASP.NET Core sie sonst ein, und mit
            // leeren Listen gälten sie für jede Adresse.
            options.ForwardedHeaders = ForwardedHeaders.None;
            return;
        }

        // ForwardLimit bleibt 1: Die App liest nur den letzten Eintrag, den Caddy selbst setzt.
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownProxies.Add(proxy);
    }
}
