using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Vertrag zwischen Regeln und Katalog, am Testkatalog 2099: testabzug beim Kanton (Einkommen und Vermögen) und beim Bund (Einkommen, automatisch).</summary>
public sealed class RuleContractTests : IDisposable
{
    private static readonly ParameterRef CantonMax = ParameterRef.Parse("be:testabzug.max");
    private static readonly ParameterRef FederalMax = ParameterRef.Parse("ch:testabzug.max");

    private static readonly TaxpayerProfile Profile = new() { Persons = [new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain) }] };

    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    public static TheoryData<string, string> Violations => new()
    {
        { "rule_id", "Die Auswertung nennt die Regel «anders» statt «testabzug»." },
        { "duplicate", "be income person:1: Die Zeile kommt mehrfach vor." },
        { "unknown_jurisdiction", "zh income person:1: Die Steuerhoheit zh gibt es im Katalog 2099 nicht." },
        { "unknown_tax_kind", "ch wealth person:1: Diese Steuerart gibt es bei ch nicht." },
        { "not_offered_but_offered", "be income person:1: «gibt es nicht», obwohl der Abzug bei be in deductions.yaml steht." },
        { "automatic_without_flag", "be income person:1: «automatisch» nur, wenn deductions.yaml den Abzug bei be mit automatic: true führt." },
        { "scope_outside_profile", "be income person:2: Den Bezug person:2 gibt es im Profil nicht." },
        { "negative_amount", "be income person:1: Beträge sind nicht negativ; die Regel liefert likely, abziehbar -1." },
        { "needs_check_without_question", "be income person:1: «Bitte prüfen» braucht mindestens eine offene Frage (OpenQuestions)." },
        { "unknown_message", "be income person:1: Den Text «fehlt» gibt es beim Abzug unter messages nicht." },
        { "undeclared_parameter", "be income person:1: be:testabzug.stichtag fehlt in Parameters der Regel." },
        { "parameter_of_other_jurisdiction", "be income person:1: ch:testabzug.max gehört zu einer anderen Steuerhoheit." },
        { "tip_message", "Tipp person:1: Den Text «fehlt» gibt es beim Abzug unter messages nicht." },
        { "tip_scope", "Tipp child:1: Diesen Bezug gibt es im Profil nicht." },
    };

    [Fact]
    public void Test_rule_keeps_the_contract()
    {
        var parameters = workspace.Parameters();
        var rule = new TestRule();

        Assert.Empty(RuleContract.CheckDeclaration(rule, parameters));
        Assert.Empty(RuleContract.Check(rule, rule.Evaluate(Profile, parameters), Profile, parameters, workspace.Export()));
    }

    [Theory]
    [MemberData(nameof(Violations))]
    public void Violation_is_reported(string violation, string message)
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, null, null, null, [], []);
        var tip = new Tip(new MessageRef("bitte_pruefen"), Scope.Person(1));
        var evaluation = violation switch
        {
            "rule_id" => new RuleEvaluation("anders", [line], []),
            "duplicate" => Evaluation(line, line),
            "unknown_jurisdiction" => Evaluation(line with { Jurisdiction = new JurisdictionId("zh") }),
            "unknown_tax_kind" => Evaluation(line with { Jurisdiction = JurisdictionId.Ch, TaxKind = TaxKind.Wealth }),
            "not_offered_but_offered" => Evaluation(line with { Status = Applicability.NotOffered }),
            "automatic_without_flag" => Evaluation(line with { Status = Applicability.Automatic }),
            "scope_outside_profile" => Evaluation(line with { Scope = Scope.Person(2) }),
            "negative_amount" => Evaluation(line with { Deductible = -1 }),
            "needs_check_without_question" => Evaluation(line with { Status = Applicability.NeedsCheck }),
            "unknown_message" => Evaluation(line with { Status = Applicability.NeedsCheck, OpenQuestions = [new MessageRef("fehlt")] }),
            "undeclared_parameter" => Evaluation(line with { UsedParameters = [ParameterRef.Parse("be:testabzug.stichtag")] }),
            "parameter_of_other_jurisdiction" => Evaluation(line with { UsedParameters = [FederalMax] }),
            "tip_message" => new RuleEvaluation("testabzug", [line], [tip with { Message = new MessageRef("fehlt") }]),
            "tip_scope" => new RuleEvaluation("testabzug", [line], [tip with { Scope = Scope.Child(1) }]),
            _ => throw new ArgumentOutOfRangeException(nameof(violation)),
        };

        Assert.Contains(message, Check("testabzug", evaluation));
    }

    /// <summary>Gilt der Abzug bei einer Steuerhoheit nur für eine Steuerart, gibt es für die andere keine Zeile.</summary>
    [Fact]
    public void Line_for_a_tax_kind_without_the_deduction_is_reported()
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Wealth, Scope.Person(1), Applicability.NotApplicable, null, null, null, [], []);

        Assert.Equal(
            ["be wealth person:1: Den Abzug gibt es nach deductions.yaml bei be für diese Steuerart nicht; die Regel liefert not_applicable."],
            Check("test-checkliste", new RuleEvaluation("test-checkliste", [line], [])));
    }

    [Fact]
    public void Not_offered_where_the_deduction_is_missing_is_allowed()
    {
        var line = new ResultLine(JurisdictionId.Ch, TaxKind.Income, Scope.Household, Applicability.NotOffered, null, null, null, [], []);

        Assert.Empty(Check("test-checkliste", new RuleEvaluation("test-checkliste", [line], [])));
    }

    /// <summary>Fehlt der Abzug im Katalog des Jahrs (öffentlich: nicht verifiziert), liefert die Regel nichts.</summary>
    [Fact]
    public void Rule_without_deduction_in_the_catalog_returns_nothing()
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.NotApplicable, null, null, null, [], []);

        Assert.Equal(["Den Abzug gibt es im Katalog 2099 nicht; die Regel darf weder Zeilen noch Tipps liefern."], Check("fehlt", new RuleEvaluation("fehlt", [line], [])));
        Assert.Empty(Check("fehlt", new RuleEvaluation("fehlt", [], [])));
    }

    [Fact]
    public void Declaration_names_existing_fields_and_listed_parameters()
    {
        var rule = new DelegateRule(
            "test-checkliste",
            ["person.employment", "person.hobby"],
            [ParameterRef.Parse("be:testabzug.max"), ParameterRef.Parse("ch:testabzug.max")],
            (_, _) => new RuleEvaluation("test-checkliste", [], []));

        Assert.Equal(
            [
                "InputFields: Das Feld «person.hobby» gibt es im Antwortmodell nicht.",
                "Parameters: be:testabzug.max steht im Katalog 2099 beim Abzug nicht unter be.parameters (AK-6.2).",
                "Parameters: ch:testabzug.max: Den Abzug gibt es im Katalog 2099 bei ch nicht.",
            ],
            RuleContract.CheckDeclaration(rule, workspace.Parameters()));
    }

    private static RuleEvaluation Evaluation(params ResultLine[] lines) => new("testabzug", lines, []);

    private List<string> Check(string id, RuleEvaluation evaluation)
    {
        var rule = new DelegateRule(id, [], [CantonMax, FederalMax], (_, _) => evaluation);
        return [.. RuleContract.Check(rule, evaluation, Profile, workspace.Parameters(), workspace.Export())];
    }
}
