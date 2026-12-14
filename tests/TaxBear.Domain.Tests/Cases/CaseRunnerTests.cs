using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Abgleich der Regeln mit den Fallbeispielen (Entscheidungsprotokoll vom 2026-12-11), mit der Testregel.</summary>
public sealed class CaseRunnerTests : IDisposable
{
    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    [Fact]
    public void Matching_cases_pass()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);

        Assert.Empty(Run());
    }

    [Theory]
    [InlineData("status: likely, limit: 1000 }\n      - { jurisdiction: be, tax_kind: wealth", "status: likely, limit: 900 }\n      - { jurisdiction: be, tax_kind: wealth", "angestellt, testabzug: be income person:1: erwartet likely, Höchstbetrag 900, die Regel liefert likely, Höchstbetrag 1000.")]
    [InlineData("status: automatic, limit: 0.7", "status: likely, limit: 0.7", "angestellt, testabzug: ch income person:1: erwartet likely, Höchstbetrag 0.7, die Regel liefert automatic, Höchstbetrag 0.7.")]
    [InlineData("status: automatic, limit: 0.7", "status: automatic", "angestellt, testabzug: ch income person:1: erwartet automatic, die Regel liefert automatic, Höchstbetrag 0.7.")]
    [InlineData("status: automatic, limit: 0.7", "status: automatic, limit: 0.7, deductible: 0.5", "angestellt, testabzug: ch income person:1: erwartet automatic, Höchstbetrag 0.7, abziehbar 0.5, die Regel liefert automatic, Höchstbetrag 0.7.")]
    [InlineData("      - { jurisdiction: be, tax_kind: wealth, scope: \"person:1\", status: likely, limit: 1000 }\n", "", "angestellt, testabzug: be wealth person:1: Das Fallbeispiel nennt diese Zeile nicht, die Regel liefert aber likely, Höchstbetrag 1000; erwartet not_applicable oder not_offered.")]
    [InlineData("status: automatic, limit: 0.7 }", "status: automatic, limit: 0.7 }\n      - { jurisdiction: be, tax_kind: income, scope: household, status: likely }", "angestellt, testabzug: be income household: erwartet likely, die Regel liefert keine Zeile.")]
    public void Differences_are_reported(string old, string replacement, string message)
    {
        Assert.Contains(old, CaseWorkspace.Employed, StringComparison.Ordinal);
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed.Replace(old, replacement, StringComparison.Ordinal));

        Assert.Equal([message], Run());
    }

    /// <summary>Zeilen, die ein Fall nicht nennt, müssen «nicht anwendbar» oder «gibt es nicht» ergeben, auch bei Regeln, die er nicht aufführt.</summary>
    [Fact]
    public void Rule_that_the_case_does_not_list_must_not_apply()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed.Split("expected:")[0] + "expected: {}");

        Assert.Equal(
            [
                "angestellt, testabzug: be income person:1: Das Fallbeispiel führt die Regel nicht auf, sie liefert aber likely, Höchstbetrag 1000; erwartet not_applicable oder not_offered.",
                "angestellt, testabzug: be wealth person:1: Das Fallbeispiel führt die Regel nicht auf, sie liefert aber likely, Höchstbetrag 1000; erwartet not_applicable oder not_offered.",
                "angestellt, testabzug: ch income person:1: Das Fallbeispiel führt die Regel nicht auf, sie liefert aber automatic, Höchstbetrag 0.7; erwartet not_applicable oder not_offered.",
            ],
            Run());
    }

    /// <summary>Ein Fall ohne die Regel und ein Fall mit ausdrücklich «nicht anwendbar» sind gleichwertig, wenn die Regel nichts zuspricht.</summary>
    [Theory]
    [InlineData("lines: []")]
    [InlineData("lines:\n      - { jurisdiction: be, tax_kind: income, scope: \"person:1\", status: not_applicable }")]
    public void Lines_that_do_not_apply_may_be_omitted(string lines)
    {
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed.Replace("lines: []", lines, StringComparison.Ordinal));
        workspace.Write("ohne-regel.yaml", CaseWorkspace.NotEmployed.Split("expected:")[0] + "expected: {}");

        Assert.Empty(Run());
    }

    [Fact]
    public void Unknown_answer_needs_a_check()
    {
        workspace.Write(
            "weiss-nicht.yaml",
            """
            title: "Erwerb unbekannt"
            profile:
              persons:
                - employment: unknown
            expected:
              testabzug:
                reason: "Ob ein unselbständiger Haupterwerb vorliegt, ist offen."
                sources:
                  - { source: be-test-merkblatt, locator: "Ziffer 10" }
                lines:
                  - { jurisdiction: be, tax_kind: income, scope: "person:1", status: needs_check }
                  - { jurisdiction: be, tax_kind: wealth, scope: "person:1", status: needs_check }
                  - { jurisdiction: ch, tax_kind: income, scope: "person:1", status: needs_check }
            """);

        Assert.Empty(Run());
    }

    /// <summary>Tipps vergleicht der Abgleich genau: erwartete und gelieferte (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</summary>
    [Fact]
    public void Expected_tips_pass()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", NotEmployedWithTip);

        Assert.Empty(Run(WithTip(Scope.Person(1))));
    }

    [Fact]
    public void Missing_tip_is_reported()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", NotEmployedWithTip);

        Assert.Equal(["nicht-erwerbstaetig, testabzug: Tipp person:1 «frueher_einzahlen»: erwartet, die Regel liefert ihn nicht."], Run());
    }

    [Fact]
    public void Unexpected_tip_is_reported()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", CaseWorkspace.NotEmployed);

        Assert.Equal(
            ["nicht-erwerbstaetig, testabzug: Tipp person:1 «frueher_einzahlen»: Das Fallbeispiel nennt diesen Tipp nicht, die Regel liefert ihn aber."],
            Run(WithTip(Scope.Person(1))));
    }

    [Fact]
    public void Tip_of_a_rule_that_the_case_does_not_list_is_reported()
    {
        workspace.Write("ohne-regel.yaml", CaseWorkspace.NotEmployed.Split("expected:")[0] + "expected: {}");

        Assert.Equal(
            ["ohne-regel, testabzug: Tipp person:1 «frueher_einzahlen»: Das Fallbeispiel führt die Regel nicht auf, sie liefert aber diesen Tipp."],
            Run(WithTip(Scope.Person(1))));
    }

    /// <summary>Erwartungen zu Regeln, die es noch nicht gibt, darf Sandro vorab erfassen; geprüft werden nur registrierte Regeln.</summary>
    [Fact]
    public void Only_registered_rules_are_compared()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed.Replace("status: automatic", "status: likely", StringComparison.Ordinal));

        Assert.Empty(CaseRunner.Run(workspace.LoadValid(), [], workspace.Export()));
    }

    /// <summary>Wie <see cref="CaseWorkspace.NotEmployed"/>, mit dem Tipp des Testabzugs.</summary>
    private const string NotEmployedWithTip = CaseWorkspace.NotEmployed + "\n    tips:\n      - { scope: \"person:1\", tip: frueher_einzahlen }";

    private IReadOnlyList<string> Run() => Run(new TestRule());

    private IReadOnlyList<string> Run(IDeductionRule rule) => CaseRunner.Run(workspace.LoadValid(), [rule], workspace.Export());

    /// <summary>Die Testregel, die zusätzlich den Tipp des Testabzugs liefert.</summary>
    private static DelegateRule WithTip(Scope scope)
    {
        var rule = new TestRule();
        return new DelegateRule(
            rule.Id,
            rule.InputFields,
            rule.Parameters,
            (profile, parameters) => rule.Evaluate(profile, parameters) with { Tips = [new Tip(new MessageRef("frueher_einzahlen"), scope)] });
    }
}
