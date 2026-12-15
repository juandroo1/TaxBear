using System.Globalization;
using System.Text.Json;

using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;

namespace TaxBear.Web.Client.Catalogs;

/// <summary>
/// Der Katalog eines angebotenen Steuerjahrs, bereit für den Fragebogen: geprüfter Ablauf und Parameter. Die Abzüge liest
/// er erst, wenn die Auswertung sie zum ersten Mal braucht (Entscheidungsprotokoll vom 2026-12-15, Task 5.4b).
/// </summary>
public sealed class LoadedTaxYear
{
    // Die Antwort von GET /api/catalog/{jahr}, aus der die Auswertung die Abzüge liest, ohne neuen Request.
    private readonly byte[] response;
    private EvaluationCatalog? evaluation;

    /// <param name="questionnaire">Der Katalog ohne die Abzüge.</param>
    /// <param name="parameters">Die Parameter für die Fragen, aus dem Katalog ohne die Abzüge.</param>
    /// <param name="response">Die Antwort des Servers mit dem ganzen Katalog.</param>
    public LoadedTaxYear(OfferedTaxYear offer, CatalogQuestionnairePart questionnaire, QuestionFlow flow, TaxYearParameters parameters, byte[] response)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(questionnaire);
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(response);
        Offer = offer;
        Questionnaire = questionnaire;
        Flow = flow;
        Parameters = parameters;
        this.response = response;
    }

    public OfferedTaxYear Offer { get; }

    /// <summary>Der Katalog ohne die Abzüge: alles, was der Fragebogen bis zur Auswertung braucht.</summary>
    public CatalogQuestionnairePart Questionnaire { get; }

    public QuestionFlow Flow { get; }

    /// <summary>
    /// Die Parameter für die Fragen. Welche Parameter ein Abzug nutzt, steht erst im Katalog der Auswertung
    /// (<see cref="ForEvaluation"/>).
    /// </summary>
    public TaxYearParameters Parameters { get; }

    public int TaxYear => Offer.TaxYear;

    /// <summary>Ein Entwurf mit unverifizierten Angaben, nur im Entwicklungsmodus angeboten.</summary>
    public bool IsDraft => Offer.Status == "draft";

    /// <summary>Eine Quelle aus dem Register des Steuerjahrs, z. B. für den Link bei einem Ende des Fragebogens.</summary>
    public CatalogSource? Source(string id) => Questionnaire.Sources.FirstOrDefault(source => source.Id == id);

    /// <summary>
    /// Der ganze Katalog mit den Abzügen und die Parameter dazu, für die Auswertung. Beim ersten Aufruf liest er die Abzüge
    /// aus der Antwort des Servers; danach gibt er dasselbe Ergebnis zurück.
    /// </summary>
    /// <exception cref="CatalogLoadException">Die Abzüge lassen sich nicht lesen.</exception>
    public EvaluationCatalog ForEvaluation()
    {
        if (evaluation is null)
        {
            try
            {
                var deductions = JsonSerializer.Deserialize(response, CatalogContractJsonContext.Default.CatalogDeductionsPart)
                    ?? throw new CatalogLoadException($"Der Katalog {TaxYear} ist leer.");
                var catalog = Questionnaire.With(deductions.Deductions);
                evaluation = new EvaluationCatalog(catalog, TaxYearParameters.From(catalog));
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException or FormatException)
            {
                throw new CatalogLoadException($"Die Abzüge des Katalogs {TaxYear} konnten nicht gelesen werden.", exception);
            }
        }

        return evaluation;
    }
}

/// <summary>Der ganze Katalog eines Steuerjahrs mit seinen Parametern, für die Auswertung.</summary>
public sealed record EvaluationCatalog(TaxYearCatalog Catalog, TaxYearParameters Parameters);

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
/// <remarks>
/// Die Antworten nimmt der Client als Bytes entgegen, wie sie der Browser vorgeladen hat (Preload-Links der Seite des
/// Fragebogens), und liest von jedem Katalog zuerst alles ausser den Abzügen (Entscheidungsprotokoll vom 2026-12-15,
/// Task 5.4b).
/// </remarks>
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
            var index = JsonSerializer.Deserialize(await http.GetByteArrayAsync("api/catalog"), CatalogContractJsonContext.Default.CatalogIndex)
                ?? throw new CatalogLoadException("Der Server hat keine Steuerjahre geliefert.");
            var responses = await Task.WhenAll(index.Years.Select(year => http.GetByteArrayAsync(
                string.Create(CultureInfo.InvariantCulture, $"api/catalog/{year.TaxYear}"))));

            var years = new List<LoadedTaxYear>();
            for (var position = 0; position < index.Years.Count; position++)
            {
                var offer = index.Years[position];
                var response = responses[position];
                var questionnaire = JsonSerializer.Deserialize(response, CatalogContractJsonContext.Default.CatalogQuestionnairePart)
                    ?? throw new CatalogLoadException($"Der Katalog {offer.TaxYear} ist leer.");

                // Fragen und Parameter brauchen die Abzüge nicht; die Auswertung liest sie später aus derselben Antwort.
                var catalog = questionnaire.With([]);
                var compilation = QuestionFlow.Compile(catalog);
                if (compilation.Flow is not { } flow)
                {
                    throw new CatalogLoadException($"Die Fragen des Katalogs {offer.TaxYear} haben Fehler: {compilation.Issues[0].Message}");
                }

                years.Add(new LoadedTaxYear(offer, questionnaire, flow, TaxYearParameters.From(catalog), response));
            }

            return new LoadedCatalogs(index.IncludesUnverified, years);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException)
        {
            throw new CatalogLoadException("Die Kataloge konnten nicht geladen werden.", exception);
        }
    }
}
