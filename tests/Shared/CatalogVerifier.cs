using TaxBear.Catalog;
using TaxBear.Catalog.Fingerprints;

namespace TaxBear.Tests.Shared;

/// <summary>
/// Setzt im Testkatalog Verifizierungsvermerke mit dem aktuellen Fingerprint, so wie Sandro es nach eigener Prüfung im
/// echten Katalog tut, und veröffentlicht ihn. Nur für die erfundenen Einträge von <see cref="CatalogFixture"/>.
/// </summary>
internal static class CatalogVerifier
{
    public static void VerifyParameter(this CatalogFixture fixture, string jurisdiction, string key, string date = "2099-06-30") =>
        Stamp(fixture, $"parameters.{jurisdiction}.yaml", $"  - key: {key}\n", Fingerprint(fixture, EntryFingerprint.ParameterType, jurisdiction, key), date);

    public static void VerifyDeduction(this CatalogFixture fixture, string id, string date = "2099-06-30") =>
        Stamp(fixture, "deductions.yaml", $"  - id: {id}\n", Fingerprint(fixture, EntryFingerprint.DeductionType, null, id), date);

    /// <summary>Status <c>published</c> mit Veröffentlichungsdatum.</summary>
    public static void Publish(this CatalogFixture fixture, string date = "2099-06-30") =>
        fixture.Replace("catalog.yaml", "status: draft\n", $"status: published\npublished_on: {date}\n");

    private static string Fingerprint(CatalogFixture fixture, string type, string? jurisdiction, string id) =>
        CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today).Years
            .Single(year => year.TaxYear == CatalogFixture.Year).Entries
            .Single(entry => entry.Type == type && entry.Jurisdiction == jurisdiction && entry.Id == id)
            .Fingerprint?.Value
        ?? throw new InvalidOperationException($"{type} {jurisdiction}:{id} hat keinen Fingerprint.");

    /// <summary>Ersetzt das erste <c>verified: null</c> nach dem Beginn des Eintrags.</summary>
    private static void Stamp(CatalogFixture fixture, string file, string entryStart, string fingerprint, string date)
    {
        const string Unverified = "verified: null";
        var content = fixture.Read(file);
        var start = content.IndexOf(entryStart, StringComparison.Ordinal);
        var stamp = start < 0 ? -1 : content.IndexOf(Unverified, start, StringComparison.Ordinal);
        if (stamp < 0)
        {
            throw new InvalidOperationException($"In {file} fehlt ein unverifizierter Eintrag «{entryStart.Trim()}».");
        }

        File.WriteAllText(
            Path.Combine(fixture.YearDirectory, file),
            string.Concat(content.AsSpan(0, stamp), $"verified: {{ by: sandro, at: {date}, fingerprint: \"{fingerprint}\" }}", content.AsSpan(stamp + Unverified.Length)));
    }
}
