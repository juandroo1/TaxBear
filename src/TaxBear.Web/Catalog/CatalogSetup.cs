using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace TaxBear.Web.Catalog;

/// <summary>Ort des Katalogs; im Image und im Build-Output der Ordner <c>catalog</c> neben der App.</summary>
internal sealed class CatalogOptions
{
    public string Directory { get; set; } = Path.Combine(AppContext.BaseDirectory, "catalog");
}

/// <summary>Katalog-API: Dienste, Laden beim Start und <c>TAXBEAR_SHOW_UNVERIFIED</c> (Task 1.9).</summary>
internal static class CatalogSetup
{
    /// <summary>
    /// Mit <c>true</c> läuft TaxBear im Demo-Modus (Spec 002): Die API liefert auch Entwürfe und nicht verifizierte Angaben,
    /// die Seiten kennzeichnen sie, und jede Antwort trägt <c>X-Robots-Tag</c>.
    /// </summary>
    public const string ShowUnverifiedSetting = "TAXBEAR_SHOW_UNVERIFIED";

    /// <summary>Kategorie der Meldungen beim Laden des Katalogs.</summary>
    public const string LogCategory = "TaxBear.Web.Catalog";

    public static IServiceCollection AddTaxBearCatalog(this IServiceCollection services)
    {
        services.AddOptions<CatalogOptions>();
        services.TryAddSingleton(TimeProvider.System);

        // Die Einstellungen werden erst beim Laden gelesen, damit Tests sie über Konfiguration und Dienste ersetzen können.
        services.AddSingleton(provider => CatalogStore.Load(
            provider.GetRequiredService<IOptions<CatalogOptions>>().Value.Directory,
            ShowUnverified(provider.GetRequiredService<IConfiguration>()[ShowUnverifiedSetting]),
            DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime),
            provider.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory)));

        return services;
    }

    /// <summary>Lädt und prüft den Katalog, bevor der Server Anfragen annimmt; mit Fehlern startet <c>web</c> nicht.</summary>
    public static void LoadCatalog(this WebApplication app) => _ = app.Services.GetRequiredService<CatalogStore>();

    /// <summary>Leer heisst <c>false</c>; ausser <c>true</c> und <c>false</c> verhindert jeder Wert den Start.</summary>
    internal static bool ShowUnverified(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return bool.TryParse(value, out var show)
            ? show
            : throw new InvalidOperationException($"{ShowUnverifiedSetting} muss true oder false sein, nicht «{value}».");
    }
}
