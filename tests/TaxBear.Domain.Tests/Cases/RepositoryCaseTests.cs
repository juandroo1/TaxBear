using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Die Regeln aus <see cref="RuleRegistry"/> an den Fallbeispielen im Repository, je Steuerjahr des Katalogs
/// (plan.md, Abschnitt 4, «Fallbeispiele»). Die Parameter kommen aus dem Katalog im Repository, auch unverifizierte.
/// </summary>
public sealed class RepositoryCaseTests
{
    /// <summary>Mindestzahl der Fallbeispiele je Steuerjahr (spec.md, Abschnitt 6, «Fachliche Korrektheit»).</summary>
    public const int MinimumCases = 30;

    public static TheoryData<int> Years => RepositoryCases.Years;

    [Theory]
    [MemberData(nameof(Years))]
    public void Cases_are_valid(int taxYear)
    {
        var set = Load(taxYear);

        Assert.True(set.Issues.Count == 0, string.Join(Environment.NewLine, set.Issues));
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Rules_give_the_expected_lines(int taxYear)
    {
        var failures = CaseRunner.Run(Load(taxYear), RuleRegistry.All, RepositoryCases.Export(taxYear));

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Every_rule_is_covered_or_pending(int taxYear)
    {
        var failures = Coverage.Check(Load(taxYear), RuleRegistry.All, TaxYearParameters.From(RepositoryCases.Export(taxYear)));

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Every_tip_is_expected_in_a_case(int taxYear)
    {
        var failures = Coverage.CheckTips(Load(taxYear), RepositoryCases.Export(taxYear));

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Ein Steuerjahr hat mindestens <see cref="MinimumCases"/> Fallbeispiele (spec.md, Abschnitt 6; Task 2.11), sobald keine
    /// Regel mehr auf <see cref="CaseLoader.PendingFile"/> steht; 2027 ist das ab Task 2.13 so (Entscheidungsprotokoll vom
    /// 2026-12-23, Task 2.12).
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Years_without_pending_rules_have_at_least_the_minimum(int taxYear)
    {
        var set = Load(taxYear);
        var count = set.Cases.Count;

        Assert.True(set.Pending.Count > 0 || count >= MinimumCases, $"{taxYear}: {count} Fallbeispiele, verlangt sind mindestens {MinimumCases}.");
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void Rules_read_only_their_input_fields(int taxYear)
    {
        var set = Load(taxYear);
        var parameters = TaxYearParameters.From(RepositoryCases.Export(taxYear));

        var failures = RuleRegistry.All
            .SelectMany(rule => InputFieldCheck.Check(rule, set.Cases.Select(file => (file.Name, file.Profile)), parameters))
            .ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>Eine Regel je Abzug: Die ID ist eindeutig und steht in deductions.yaml mindestens eines Steuerjahrs.</summary>
    [Fact]
    public void Rule_ids_are_unique_deductions()
    {
        var deductions = RepositoryCases.Validation.Years
            .SelectMany(year => year.Deductions?.Deductions.Select(deduction => deduction.Id) ?? [])
            .ToHashSet(StringComparer.Ordinal);

        Assert.Empty(RuleRegistry.All.GroupBy(rule => rule.Id).Where(group => group.Count() > 1).Select(group => group.Key));
        Assert.All(RuleRegistry.All, rule => Assert.Contains(rule.Id, deductions));
    }

    /// <summary>Das Schema für Editoren entsteht aus dem Antwortmodell und muss mit ihm übereinstimmen.</summary>
    [Fact]
    public void Case_schema_file_is_up_to_date()
    {
        var expected = CaseSchema.Text();
        var actual = File.ReadAllText(RepositoryLayout.PathOf(CaseSchema.RelativePath)).ReplaceLineEndings("\n");
        if (actual != expected)
        {
            var generated = Path.Combine(AppContext.BaseDirectory, "case.schema.json");
            File.WriteAllText(generated, expected);
            Assert.Fail($"{CaseSchema.RelativePath} passt nicht zum Antwortmodell. Die neue Fassung liegt in {generated}; kopiere sie nach {CaseSchema.RelativePath}.");
        }
    }

    /// <summary>Die Feldliste in tests/cases/README.md entsteht aus dem Antwortmodell und muss mit ihm übereinstimmen.</summary>
    [Fact]
    public void Field_list_is_up_to_date()
    {
        var actual = File.ReadAllText(RepositoryLayout.PathOf(CaseFieldList.RelativePath)).ReplaceLineEndings("\n");
        var expected = CaseFieldList.Update(actual);

        Assert.True(expected is not null, $"In {CaseFieldList.RelativePath} fehlen die Marker der Feldliste: {CaseFieldList.Start} und {CaseFieldList.End}");
        if (actual != expected)
        {
            var generated = Path.Combine(AppContext.BaseDirectory, "README.md");
            File.WriteAllText(generated, expected);
            Assert.Fail($"Die Feldliste in {CaseFieldList.RelativePath} passt nicht zum Antwortmodell. Die neue Fassung liegt in {generated}; kopiere sie nach {CaseFieldList.RelativePath}.");
        }
    }

    private static CaseSet Load(int taxYear)
    {
        Assert.True(RepositoryCases.Validation.IsValid, "Der Katalog im Repository hat Fehler; siehe catalog validate.");
        return RepositoryCases.Cases(taxYear);
    }
}
