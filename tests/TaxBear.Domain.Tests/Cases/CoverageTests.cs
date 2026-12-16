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

    [Fact]
    public void Exception_replaces_a_missing_side()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write(CaseLoader.ExceptionsFile, CaseWorkspace.Exceptions);

        Assert.Empty(Check());
    }

    [Fact]
    public void Exception_covers_only_its_jurisdiction_and_side()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write(CaseLoader.ExceptionsFile, CaseWorkspace.Exceptions.Split("  - rule: testabzug\n    jurisdiction: ch", StringSplitOptions.None)[0]);

        Assert.Equal(["testabzug: Es fehlen Fallbeispiele 2099: ch nicht erfüllt. Ergänze sie oder setze die Regel auf coverage-pending.yaml."], Check());
    }

    [Fact]
    public void Exception_for_a_covered_side_fails()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(CaseLoader.ExceptionsFile, CaseWorkspace.Exceptions);

        Assert.Equal(
            [
                "coverage-exceptions.yaml: Die Ausnahme «testabzug, be nicht erfüllt» trifft 2099 nicht zu: Ein Fall deckt die Seite ab, oder den Abzug gibt es dort nicht. Streiche sie.",
                "coverage-exceptions.yaml: Die Ausnahme «testabzug, ch nicht erfüllt» trifft 2099 nicht zu: Ein Fall deckt die Seite ab, oder den Abzug gibt es dort nicht. Streiche sie.",
            ],
            Check());
    }

    [Fact]
    public void Exceptions_name_only_registered_rules()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(CaseLoader.ExceptionsFile, CaseWorkspace.Exceptions.Replace("rule: testabzug", "rule: test-checkliste", StringComparison.Ordinal));

        Assert.Equal(["coverage-exceptions.yaml: «test-checkliste» ist keine registrierte Regel (RuleRegistry)."], Check());
    }

    /// <summary>Fehlt der Abzug im Katalog des Jahrs, gibt es nichts abzudecken.</summary>
    [Fact]
    public void Rule_without_deduction_in_the_catalog_needs_no_cases()
    {
        var rule = new DelegateRule("fehlt", [], [], (_, _) => new RuleEvaluation("fehlt", [], []));

        Assert.Empty(Coverage.Check(workspace.LoadValid(), [rule], workspace.Parameters()));
    }

    /// <summary>Jeder Tipp im Katalog kommt in mindestens einem Fall vor (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</summary>
    [Fact]
    public void Every_tip_of_the_catalog_needs_a_case()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        Assert.Equal(["testabzug: Kein Fallbeispiel 2099 erwartet den Tipp «frueher_einzahlen»."], Coverage.CheckTips(workspace.LoadValid(), workspace.Export()));

        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed + "\n    tips:\n      - { scope: \"person:1\", tip: frueher_einzahlen }");
        Assert.Empty(Coverage.CheckTips(workspace.LoadValid(), workspace.Export()));
    }

    /// <summary>
    /// Solange eine Regel in coverage-pending.yaml steht, brauchen auch ihre Tipps noch keinen Fall, etwa in einem neuen
    /// Steuerjahr ohne Fallbeispiele (Entscheidungsprotokoll vom 2026-12-16, Task 7.3).
    /// </summary>
    [Fact]
    public void Tips_of_a_pending_rule_need_no_case_yet()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);
        workspace.Write(CaseLoader.PendingFile, "rules: [testabzug]");

        Assert.Empty(Coverage.CheckTips(workspace.LoadValid(), workspace.Export()));
    }

    private IReadOnlyList<string> Check() => Coverage.Check(workspace.LoadValid(), [new TestRule()], workspace.Parameters());
}
