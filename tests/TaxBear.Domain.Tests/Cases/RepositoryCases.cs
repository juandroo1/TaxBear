using TaxBear.Catalog;
using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Katalog und Fallbeispiele im Repository: je Steuerjahr in <c>catalog/</c> ein Ordner <c>tests/cases/&lt;jahr&gt;</c>.</summary>
internal static class RepositoryCases
{
    private static readonly Lazy<CatalogValidationResult> Catalog =
        new(() => CatalogValidator.Validate(RepositoryLayout.PathOf("catalog"), DateOnly.FromDateTime(DateTime.UtcNow)));

    public static CatalogValidationResult Validation => Catalog.Value;

    /// <summary>Alle Steuerjahre des Katalogs, für Theorien.</summary>
    public static TheoryData<int> Years => [.. Catalog.Value.Years.Select(year => year.TaxYear)];

    public static CatalogYearResult CatalogYear(int taxYear) => Catalog.Value.Years.Single(year => year.TaxYear == taxYear);

    /// <summary>Der ganze Katalog des Jahrs, mit unverifizierten Angaben: Die Fallbeispiele prüfen die Regeln mit den Werten im Repository.</summary>
    public static TaxYearCatalog Export(int taxYear) => CatalogExport.Export(CatalogYear(taxYear), includeUnverified: true);

    public static CaseSet Cases(int taxYear) =>
        CaseLoader.Load(RepositoryLayout.PathOf($"tests/cases/{taxYear}"), taxYear, CatalogYear(taxYear));
}
