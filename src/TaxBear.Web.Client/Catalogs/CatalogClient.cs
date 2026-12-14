using System.Globalization;
using System.Net.Http.Json;

using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;

namespace TaxBear.Web.Client.Catalogs;

/// <summary>Der Katalog eines angebotenen Steuerjahrs, bereit für den Fragebogen: geprüfter Ablauf und Parameter.</summary>
public sealed record LoadedTaxYear(OfferedTaxYear Offer, TaxYearCatalog Catalog, QuestionFlow Flow, TaxYearParameters Parameters)
{
    public int TaxYear => Offer.TaxYear;

    /// <summary>Ein Entwurf mit unverifizierten Angaben, nur im Entwicklungsmodus angeboten.</summary>
    public bool IsDraft => Offer.Status == "draft";

    /// <summary>Eine Quelle aus dem Register des Steuerjahrs, z. B. für den Link bei einem Ende des Fragebogens.</summary>
    public CatalogSource? Source(string id) => Catalog.Sources.FirstOrDefault(source => source.Id == id);
}

/// <summary>Alle angebotenen Steuerjahre in der Reihenfolge des Servers.</summary>
/// <param name="IncludesUnverified">Der Server liefert auch Entwürfe und unverifizierte Angaben (Entwicklungsmodus).</param>
public sealed record LoadedCatalogs(bool IncludesUnverified, IReadOnlyList<LoadedTaxYear> Years)
{
    /// <summary>Das Steuerjahr, falls es angeboten wird.</summary>
    public LoadedTaxYear? Find(int? taxYear) => Years.FirstOrDefault(year => year.TaxYear == taxYear);
}

/// <summary>Der Katalog liess sich nicht laden oder nicht als Fragebogen verwenden.</summary>
public sealed class CatalogLoadException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Lädt die Kataloge vom Server (Entscheidungsprotokoll vom 2026-12-14, Task 3.2): zuerst <c>/api/catalog</c>, danach
/// immer die Kataloge aller angebotenen Steuerjahre, unabhängig von den Antworten und von der Wahl des Steuerjahrs. Das
/// geschieht einmal je Laufzeit des Clients; danach folgen keine Requests mehr. Nach einem Fehler lädt der nächste Aufruf
/// neu.
/// </summary>
public sealed class CatalogClient(HttpClient http)
{
    private Task<LoadedCatalogs>? loading;

    public Task<LoadedCatalogs> LoadAsync()
    {
        if (loading is null || loading.IsFaulted || loading.IsCanceled)
        {
            loading = LoadCoreAsync();
        }

        return loading;
    }

    private async Task<LoadedCatalogs> LoadCoreAsync()
    {
        try
        {
            var index = await http.GetFromJsonAsync("api/catalog", CatalogContractJsonContext.Default.CatalogIndex)
                ?? throw new CatalogLoadException("Der Server hat keine Steuerjahre geliefert.");
            var catalogs = await Task.WhenAll(index.Years.Select(year => http.GetFromJsonAsync(
                string.Create(CultureInfo.InvariantCulture, $"api/catalog/{year.TaxYear}"),
                CatalogContractJsonContext.Default.TaxYearCatalog)));

            var years = new List<LoadedTaxYear>();
            for (var position = 0; position < index.Years.Count; position++)
            {
                var offer = index.Years[position];
                var catalog = catalogs[position] ?? throw new CatalogLoadException($"Der Katalog {offer.TaxYear} ist leer.");
                var compilation = QuestionFlow.Compile(catalog);
                if (compilation.Flow is not { } flow)
                {
                    throw new CatalogLoadException($"Die Fragen des Katalogs {offer.TaxYear} haben Fehler: {compilation.Issues[0].Message}");
                }

                years.Add(new LoadedTaxYear(offer, catalog, flow, TaxYearParameters.From(catalog)));
            }

            return new LoadedCatalogs(index.IncludesUnverified, years);
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException or NotSupportedException or TaskCanceledException)
        {
            throw new CatalogLoadException("Die Kataloge konnten nicht geladen werden.", exception);
        }
    }
}
