using System.Globalization;

using Microsoft.Extensions.Localization;

using TaxBear.Catalog;
using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Client.Resources;

using PageTexts = TaxBear.Web.Resources.Pages;

namespace TaxBear.Web.Content;

/// <summary>
/// Was Startseite und «So funktioniert TaxBear» über ein angebotenes Steuerjahr sagen (Task 5.1, AK-1.2): Steuerjahr und
/// Steuererklärung, Stand der Daten und die Wegleitungen, nach denen der Ort in der Steuererklärung noch steht.
/// </summary>
internal static class OfferedYearText
{
    /// <summary>«Steuerjahr 2026, Steuererklärung 2027».</summary>
    public static string Year(IStringLocalizer<PageTexts> texts, int taxYear)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return texts["YearLine", taxYear, taxYear + 1].Value;
    }

    /// <summary>
    /// «Stand der Daten: 15. Januar 2027» bzw. «Stand der Daten: noch nichts verifiziert»; bei einem Entwurf (nur im
    /// Entwicklungsmodus) mit «Entwurf, » davor. Das Datum steht in fester Schreibweise, unabhängig von der Kultur.
    /// </summary>
    public static string Status(IStringLocalizer<PageTexts> texts, IStringLocalizer<Texts> valueTexts, TaxYearCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(catalog);
        var dataAsOf = catalog.DataAsOf is { } date
            ? texts["DataAsOf", ValueText.Date(valueTexts, DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture))].Value
            : texts["DataAsOfNone"].Value;
        return catalog.Status == CatalogExport.Published ? dataAsOf : texts["DraftStatus", dataAsOf].Value;
    }

    /// <summary>
    /// Jahre der Wegleitungen vor dem Steuerjahr, nach denen gelieferte Einträge den Ort in der Steuererklärung nennen
    /// («gemäss Wegleitung 2025», AK-3.2), aufsteigend; leer, wenn alle der Wegleitung des Steuerjahrs folgen.
    /// </summary>
    public static IReadOnlyList<int> OlderGuideYears(TaxYearCatalog catalog) =>
        OlderYears(catalog, deduction => deduction.Location?.GuideYear);

    /// <summary>
    /// Jahre von TaxMe-Online vor dem Steuerjahr, nach denen gelieferte Einträge den Ort in TaxMe-Online nennen
    /// («gemäss TaxMe-Online 2025», AK-3.2; Task 7.6), aufsteigend; leer, wenn alle TaxMe-Online des Steuerjahrs folgen.
    /// </summary>
    public static IReadOnlyList<int> OlderTaxmeYears(TaxYearCatalog catalog) =>
        OlderYears(catalog, deduction => deduction.Taxme?.TaxmeYear);

    private static List<int> OlderYears(TaxYearCatalog catalog, Func<CatalogDeduction, int?> year)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return
        [
            .. catalog.Deductions
                .Select(year)
                .OfType<int>()
                .Where(value => value < catalog.TaxYear)
                .Distinct()
                .Order(),
        ];
    }
}
