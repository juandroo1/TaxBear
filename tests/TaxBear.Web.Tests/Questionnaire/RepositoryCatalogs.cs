using System.Text.Json;

using TaxBear.Catalog;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Kataloge und Fallbeispiele im Repository, wie der Server sie im Demo-Modus (<c>TAXBEAR_SHOW_UNVERIFIED=true</c>) liefert,
/// mit Entwürfen und nicht verifizierten Angaben. Anders als der Server auch Steuerjahre ohne Fragekarten (Spec 002, AK-1.3):
/// So prüfen die Tests des Clients die Wahl zwischen zwei Steuerjahren schon, bevor Task 001/1.11 den Entwurf 2027 füllt.
/// </summary>
internal static class RepositoryCatalogs
{
    public const int TaxYear = 2026;

    private const string PendingFile = "coverage-pending.yaml";
    private const string ExceptionsFile = "coverage-exceptions.yaml";

    private static readonly Lazy<CatalogValidationResult> Validation =
        new(() => CatalogValidator.Validate(RepositoryLayout.PathOf("catalog"), DateOnly.FromDateTime(DateTime.UtcNow)));

    private static readonly Lazy<IReadOnlyList<TaxYearCatalog>> Exported = new(() =>
    {
        Assert.True(Validation.Value.IsValid, "Der Katalog im Repository hat Fehler; siehe catalog validate.");
        return [.. Validation.Value.Years.Select(year => CatalogExport.Export(year, includeUnverified: true))];
    });

    /// <summary>Alle Steuerjahre des Katalogs in der Reihenfolge des Servers.</summary>
    public static IReadOnlyList<TaxYearCatalog> All => Exported.Value;

    public static TaxYearCatalog Of(int taxYear) => All.Single(catalog => catalog.TaxYear == taxYear);

    public static string Json(TaxYearCatalog catalog) => JsonSerializer.Serialize(catalog, CatalogContractJsonContext.Default.TaxYearCatalog);

    public static string Json(CatalogIndex index) => JsonSerializer.Serialize(index, CatalogContractJsonContext.Default.CatalogIndex);

    /// <summary>Index wie <c>GET /api/catalog</c> für die angegebenen Kataloge.</summary>
    public static CatalogIndex Index(bool includesUnverified, IEnumerable<TaxYearCatalog> catalogs) =>
        new(includesUnverified, [.. catalogs.Select(catalog => new OfferedTaxYear(catalog.TaxYear, catalog.Status, catalog.DataAsOf))]);

    /// <summary>Namen der Fallbeispiele eines Steuerjahrs, für Theorien.</summary>
    public static TheoryData<string> CaseNames(int taxYear) =>
    [
        .. Directory.EnumerateFiles(RepositoryLayout.PathOf($"tests/cases/{taxYear}"), "*.yaml")
            .Select(Path.GetFileName)
            .Where(name => name is not (PendingFile or ExceptionsFile))
            .Select(name => Path.GetFileNameWithoutExtension(name)!)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>Das Profil eines Fallbeispiels in <c>tests/cases/&lt;jahr&gt;</c>.</summary>
    public static TaxpayerProfile CaseProfile(int taxYear, string name)
    {
        var document = YamlJsonReader.Read(File.ReadAllText(RepositoryLayout.PathOf($"tests/cases/{taxYear}/{name}.yaml")));
        var profile = document.Root?["profile"] ?? throw new InvalidOperationException($"{name}: Das Fallbeispiel hat kein Profil.");
        using var json = JsonDocument.Parse(profile.ToJsonString());
        var result = ProfileJson.Read(json.RootElement);
        Assert.True(result.Issues.Count == 0, string.Join(Environment.NewLine, result.Issues.Select(issue => $"{issue.Pointer}: {issue.Message}")));
        return result.Profile;
    }
}
