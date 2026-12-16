using TaxBear.Catalog;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// AK-6.3: Ein neues Steuerjahr braucht keine Codeänderung, solange sich nur Werte ändern. Der Testkatalog 2099 wird als
/// erfundenes Jahr 2100 kopiert, nur Jahr und Werte ändern sich; dieselbe Regel liefert dann die neuen Werte
/// (Entscheidungsprotokoll vom 2026-12-11). Zum Jahr gehören auch die Jahre der Wegleitung und von TaxMe-Online und das
/// Abrufdatum einer Quelle, die für 2100 neu abgerufen ist. Den Beleg mit den echten Regeln liefern die Fallbeispiele 2027 (Task 2.13).
/// </summary>
public sealed class FollowingYearTests : IDisposable
{
    private const int FollowingYear = 2100;

    private static readonly TaxpayerProfile Employed = new() { Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }] };

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public FollowingYearTests()
    {
        var target = Path.Combine(fixture.Directory, "2100");
        Directory.CreateDirectory(target);
        foreach (var file in Directory.EnumerateFiles(fixture.YearDirectory))
        {
            var content = File.ReadAllText(file)
                .Replace("tax_year: 2099", "tax_year: 2100", StringComparison.Ordinal)
                .Replace("guide_year: 2098", "guide_year: 2099", StringComparison.Ordinal)
                .Replace("taxme_year: 2098", "taxme_year: 2099", StringComparison.Ordinal)
                .Replace("retrieved: 2098-12-20", "retrieved: 2099-01-10", StringComparison.Ordinal)
                .Replace("value: 1000", "value: 1200", StringComparison.Ordinal)
                .Replace("value: 0.7", "value: 0.75", StringComparison.Ordinal);
            File.WriteAllText(Path.Combine(target, Path.GetFileName(file)), content);
        }
    }

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Both_years_are_valid_catalogs()
    {
        var result = Validate();

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Issues));
        Assert.Equal([CatalogFixture.Year, FollowingYear], result.Years.Select(year => year.TaxYear));
    }

    [Fact]
    public void Same_rule_gives_the_values_of_each_year()
    {
        var rule = new TestRule();

        var limits = Validate().Years.ToDictionary(
            year => year.TaxYear,
            year => Limits(rule.Evaluate(Employed, TaxYearParameters.From(CatalogExport.Export(year, includeUnverified: true)))));

        Assert.Equal(["be income 1000", "be wealth 1000", "ch income 0.7"], limits[CatalogFixture.Year]);
        Assert.Equal(["be income 1200", "be wealth 1200", "ch income 0.75"], limits[FollowingYear]);
    }

    [Fact]
    public void Same_rule_keeps_the_contract_in_each_year()
    {
        var rule = new TestRule();

        foreach (var year in Validate().Years)
        {
            TaxYearCatalog catalog = CatalogExport.Export(year, includeUnverified: true);
            var parameters = TaxYearParameters.From(catalog);
            Assert.Empty(RuleContract.CheckDeclaration(rule, parameters));
            Assert.Empty(RuleContract.Check(rule, rule.Evaluate(Employed, parameters), Employed, parameters, catalog));
        }
    }

    private static List<string> Limits(RuleEvaluation evaluation) =>
        [.. evaluation.Lines.Select(line => $"{line.Jurisdiction} {TaxKinds.Names.NameOf(line.TaxKind)} {line.Limit?.ToString(System.Globalization.CultureInfo.InvariantCulture)}")];

    private CatalogValidationResult Validate() => CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today);
}
