using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Abdeckung je Steuerhoheit und Liste der offenen Regeln (Entscheidungsprotokoll vom 2026-12-11).</summary>
public sealed class CoverageTests : IDisposable
{
    private const string Missing = "testabzug: Es fehlen Fallbeispiele 2099: be nicht erfüllt, ch nicht erfüllt. Ergänze sie oder setze die Regel auf coverage-pending.yaml.";

    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    [Fact]
    public void Rule_with_fulfilled_and_not_fulfilled_cases_is_covered()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);

        Assert.Empty(Check());
    }

    [Fact]
    public void Missing_cases_are_named_per_jurisdiction()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);

        Assert.Equal([Missing], Check());
    }

    /// <summary>Nur Fälle zählen, die die Regel aufführen, mit Begründung und Quelle.</summary>
    [Fact]
    public void Case_without_the_rule_does_not_count()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("ohne-regel.yaml", CaseWorkspace.NotEmployed.Split("expected:")[0] + "expected: {}");

        Assert.Equal([Missing], Check());
    }

    [Fact]
    public void Needs_check_counts_as_neither()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(
            "weiss-nicht.yaml",
            CaseWorkspace.NotEmployed
                .Replace("[not_employed]", "unknown", StringComparison.Ordinal)
                .Replace("lines: []", "lines:\n      - { jurisdiction: be, tax_kind: income, scope: \"person:1\", status: needs_check }\n      - { jurisdiction: be, tax_kind: wealth, scope: \"person:1\", status: needs_check }\n      - { jurisdiction: ch, tax_kind: income, scope: \"person:1\", status: needs_check }", StringComparison.Ordinal));

        Assert.Equal(["testabzug: Es fehlen Fallbeispiele 2099: be erfüllt, ch erfüllt. Ergänze sie oder setze die Regel auf coverage-pending.yaml."], Check());
    }

    [Fact]
    public void Pending_rule_may_lack_cases()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write(CaseLoader.PendingFile, "rules: [testabzug]");

        Assert.Empty(Check());
    }

    [Fact]
    public void Covered_rule_leaves_the_pending_list()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(CaseLoader.PendingFile, "rules: [testabzug]");

        Assert.Equal(["testabzug: Die Regel ist 2099 abgedeckt; streiche sie in coverage-pending.yaml."], Check());
    }

    [Fact]
    public void Pending_list_names_only_registered_rules()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(CaseLoader.PendingFile, "rules: [test-checkliste]");

        Assert.Equal(["coverage-pending.yaml: «test-checkliste» ist keine registrierte Regel (RuleRegistry)."], Check());
    }

    /// <summary>Fehlt der Abzug im Katalog des Jahrs, gibt es nichts abzudecken.</summary>
    [Fact]
    public void Rule_without_deduction_in_the_catalog_needs_no_cases()
    {
        var rule = new DelegateRule("fehlt", [], [], (_, _) => new RuleEvaluation("fehlt", [], []));

        Assert.Empty(Coverage.Check(workspace.LoadValid(), [rule], workspace.Parameters()));
    }

    private IReadOnlyList<string> Check() => Coverage.Check(workspace.LoadValid(), [new TestRule()], workspace.Parameters());
}
