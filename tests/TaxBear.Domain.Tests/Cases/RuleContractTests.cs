using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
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
        { "deductible_above_limit", "be income person:1: Der abziehbare Betrag übersteigt den Höchstbetrag; die Regel liefert likely, Höchstbetrag 100, abziehbar 100.05." },
        { "needs_check_without_question", "be income person:1: «Bitte prüfen» braucht eine offene Frage (OpenQuestions) oder eine Antwort «weiss nicht» (OpenAnswers)." },
        { "open_answer_without_needs_check", "be income person:1: Antworten «weiss nicht» (OpenAnswers) gibt es nur bei «Bitte prüfen»." },
        { "open_answer_undeclared", "be income person:1: «weiss nicht» bei person.net_wage person:1: Das Feld fehlt in InputFields der Regel." },
        { "open_answer_unknown_field", "be income person:1: «weiss nicht» bei person.hobby person:1: Das Feld gibt es im Antwortmodell nicht." },
        { "open_answer_derived", "be income person:1: «weiss nicht» bei person.age person:1: Das Feld ist berechnet; zu nennen ist das Feld, nach dem gefragt wird." },
        { "open_answer_scope", "be income person:1: «weiss nicht» bei person.employment household: Das Feld gehört nicht zu diesem Bezug." },
        { "open_answer_scope_outside_profile", "be income person:1: «weiss nicht» bei person.employment person:2: Den Bezug gibt es im Profil nicht." },
        { "open_answer_answered", "be income person:1: «weiss nicht» bei person.employment person:1: Im Profil steht dort nicht «weiss nicht»." },
        { "unknown_calculation", "be income person:1: Berechnungsweg «fehlt»: Den Text gibt es beim Abzug unter calculations nicht." },
        { "calculation_missing_value", "be income person:1: Berechnungsweg «summe»: Die Platzhalter (de) [betrag, hoechstbetrag] passen nicht zu den Werten [betrag]." },
        { "calculation_extra_value", "be income person:1: Berechnungsweg «summe»: Die Platzhalter (fr) [betrag, hoechstbetrag] passen nicht zu den Werten [betrag, hoechstbetrag, tage]." },
        { "calculation_duplicate_value", "be income person:1: Berechnungsweg «summe»: Ein Wert kommt mehrfach vor." },
        { "calculation_negative_value", "be income person:1: Berechnungsweg «summe»: Der Wert betrag ist negativ." },
        { "unknown_message", "be income person:1: Den Text «fehlt» gibt es beim Abzug unter messages nicht." },
        { "undeclared_parameter", "be income person:1: be:testabzug.stichtag fehlt in Parameters der Regel." },
        { "parameter_of_other_jurisdiction", "be income person:1: ch:testabzug.max gehört zu einer anderen Steuerhoheit." },
        { "tip_message", "Tipp person:1: Den Tipp «fehlt» gibt es beim Abzug unter tips nicht." },
        { "tip_from_messages", "Tipp person:1: Den Tipp «bitte_pruefen» gibt es beim Abzug unter tips nicht." },
        { "tip_duplicate", "Tipp person:1: «frueher_einzahlen» kommt mehrfach vor." },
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
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, null, null, null, [], [], []);
        var tip = new Tip(new MessageRef("frueher_einzahlen"), Scope.Person(1));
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
            "deductible_above_limit" => Evaluation(line with { Limit = 100, Deductible = 100.05m }),
            "needs_check_without_question" => Evaluation(line with { Status = Applicability.NeedsCheck }),
            "open_answer_without_needs_check" => Evaluation(line with { OpenAnswers = [new OpenAnswer("person.employment", Scope.Person(1))] }),
            "open_answer_undeclared" => Evaluation(NeedsCheck(line, "person.net_wage", Scope.Person(1))),
            "open_answer_unknown_field" => Evaluation(NeedsCheck(line, "person.hobby", Scope.Person(1))),
            "open_answer_derived" => Evaluation(NeedsCheck(line, "person.age", Scope.Person(1))),
            "open_answer_scope" => Evaluation(NeedsCheck(line, "person.employment", Scope.Household)),
            "open_answer_scope_outside_profile" => Evaluation(NeedsCheck(line, "person.employment", Scope.Person(2))),
            "open_answer_answered" => Evaluation(NeedsCheck(line, "person.employment", Scope.Person(1))),
            "unknown_calculation" => Evaluation(line with { Calculation = new Calculation("fehlt", []) }),
            "calculation_missing_value" => Evaluation(line with { Calculation = Sum(("betrag", 100)) }),
            "calculation_extra_value" => Evaluation(line with { Calculation = Sum(("betrag", 100), ("hoechstbetrag", 1000), ("tage", 5)) }),
            "calculation_duplicate_value" => Evaluation(line with { Calculation = Sum(("betrag", 100), ("betrag", 200), ("hoechstbetrag", 1000)) }),
            "calculation_negative_value" => Evaluation(line with { Calculation = Sum(("betrag", -1), ("hoechstbetrag", 1000)) }),
            "unknown_message" => Evaluation(line with { Status = Applicability.NeedsCheck, OpenQuestions = [new MessageRef("fehlt")] }),
            "undeclared_parameter" => Evaluation(line with { UsedParameters = [ParameterRef.Parse("be:testabzug.stichtag")] }),
            "parameter_of_other_jurisdiction" => Evaluation(line with { UsedParameters = [FederalMax] }),
            "tip_message" => new RuleEvaluation("testabzug", [line], [tip with { Message = new MessageRef("fehlt") }]),
            "tip_from_messages" => new RuleEvaluation("testabzug", [line], [tip with { Message = new MessageRef("bitte_pruefen") }]),
            "tip_duplicate" => new RuleEvaluation("testabzug", [line], [tip, tip]),
            "tip_scope" => new RuleEvaluation("testabzug", [line], [tip with { Scope = Scope.Child(1) }]),
            _ => throw new ArgumentOutOfRangeException(nameof(violation)),
        };

        Assert.Contains(message, Check("testabzug", evaluation));
    }

    /// <summary>Ein Tipp aus dem Abschnitt tips des Abzugs hält den Vertrag ein, einer je Bezug (Task 4.1b).</summary>
    [Fact]
    public void Tip_from_the_tips_section_keeps_the_contract()
    {
        var couple = Profile with { Persons = [.. Profile.Persons, .. Profile.Persons] };
        var tips = new[] { new Tip(new MessageRef("frueher_einzahlen"), Scope.Person(1)), new Tip(new MessageRef("frueher_einzahlen"), Scope.Person(2)) };

        Assert.DoesNotContain(Check("testabzug", new RuleEvaluation("testabzug", [], tips), couple), problem => problem.StartsWith("Tipp", StringComparison.Ordinal));
    }

    /// <summary>Gilt der Abzug bei einer Steuerhoheit nur für eine Steuerart, gibt es für die andere keine Zeile.</summary>
    [Fact]
    public void Line_for_a_tax_kind_without_the_deduction_is_reported()
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Wealth, Scope.Person(1), Applicability.NotApplicable, null, null, null, [], [], []);

        Assert.Equal(
            ["be wealth person:1: Den Abzug gibt es nach deductions.yaml bei be für diese Steuerart nicht; die Regel liefert not_applicable."],
            Check("test-checkliste", new RuleEvaluation("test-checkliste", [line], [])));
    }

    [Fact]
    public void Not_offered_where_the_deduction_is_missing_is_allowed()
    {
        var line = new ResultLine(JurisdictionId.Ch, TaxKind.Income, Scope.Household, Applicability.NotOffered, null, null, null, [], [], []);

        Assert.Empty(Check("test-checkliste", new RuleEvaluation("test-checkliste", [line], [])));
    }

    /// <summary>Fehlt der Abzug im Katalog des Jahrs (öffentlich: nicht verifiziert), liefert die Regel nichts.</summary>
    [Fact]
    public void Rule_without_deduction_in_the_catalog_returns_nothing()
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.NotApplicable, null, null, null, [], [], []);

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

    /// <summary>«Bitte prüfen» nur wegen einer Antwort «weiss nicht», mit Berechnungsweg: Das erfüllt den Vertrag.</summary>
    [Fact]
    public void Open_answer_and_calculation_keep_the_contract()
    {
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers { Employment = Answer<Employment>.Unknown }] };
        var line = new ResultLine(
            JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.NeedsCheck, 1000, null,
            Sum(("betrag", 100), ("hoechstbetrag", 1000)), [], [new OpenAnswer("person.employment", Scope.Person(1))], [CantonMax]);

        Assert.Empty(Check("testabzug", Evaluation(line), profile));
    }

    /// <summary>Der abziehbare Betrag darf den Höchstbetrag erreichen (Task 2.11).</summary>
    [Fact]
    public void Deductible_equal_to_the_limit_keeps_the_contract()
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, 100, 100, null, [], [], [CantonMax]);

        Assert.Empty(Check("testabzug", Evaluation(line)));
    }

    public static TheoryData<string, bool, bool> SourceGaps => new()
    {
        { "register_empty", true, true },
        { "deduction_without_sources", true, false },
        { "deduction_without_locator", true, false },
        { "parameter_without_locator", false, true },
        { "parameter_missing", false, true },
    };

    /// <summary>
    /// Keine Zeile ohne Quelle (Task 2.11): Der Abzug nennt bei der Steuerhoheit Quellen aus dem Register mit
    /// Fundstelle, und jeder genutzte Parameter steht mit einer solchen Quelle im Katalog.
    /// </summary>
    [Theory]
    [MemberData(nameof(SourceGaps))]
    public void Line_without_source_is_reported(string gap, bool deductionReported, bool parameterReported)
    {
        var line = new ResultLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, 100, 50, null, [], [], [CantonMax]);
        var export = workspace.Export();
        var catalog = gap switch
        {
            "register_empty" => export with { Sources = [] },
            "deduction_without_sources" => WithCantonSources(export, _ => []),
            "deduction_without_locator" => WithCantonSources(export, sources => [.. sources.Select(source => source with { Locator = " " })]),
            "parameter_without_locator" => WithCantonParameters(export, parameters => [.. parameters.Select(parameter => parameter.Key == CantonMax.Key ? parameter with { Locator = "" } : parameter)]),
            "parameter_missing" => WithCantonParameters(export, parameters => [.. parameters.Where(parameter => parameter.Key != CantonMax.Key)]),
            _ => throw new ArgumentOutOfRangeException(nameof(gap)),
        };

        List<string> expected = [
            .. deductionReported ? ["be income person:1: Der Abzug nennt bei be keine Quelle aus dem Register."] : Array.Empty<string>(),
            .. parameterReported ? ["be income person:1: be:testabzug.max hat im Katalog keine Quelle aus dem Register mit Fundstelle."] : Array.Empty<string>(),
        ];
        Assert.Equal(expected, Check("testabzug", Evaluation(line), catalog: catalog));
    }

    /// <summary>«Gibt es nicht» braucht keine Quelle.</summary>
    [Fact]
    public void Not_offered_needs_no_source()
    {
        var notOffered = new ResultLine(JurisdictionId.Ch, TaxKind.Income, Scope.Household, Applicability.NotOffered, null, null, null, [], [], []);

        Assert.Empty(Check("test-checkliste", new RuleEvaluation("test-checkliste", [notOffered], []), catalog: workspace.Export() with { Sources = [] }));
    }

    private static TaxYearCatalog WithCantonSources(TaxYearCatalog catalog, Func<IReadOnlyList<CatalogSourceReference>, IReadOnlyList<CatalogSourceReference>> change) =>
        catalog with
        {
            Deductions = [.. catalog.Deductions.Select(deduction => deduction.Id != "testabzug" ? deduction : deduction with
            {
                Jurisdictions = deduction.Jurisdictions.ToDictionary(
                    entry => entry.Key,
                    entry => entry.Key == "be" ? entry.Value with { Sources = change(entry.Value.Sources) } : entry.Value),
            })],
        };

    private static TaxYearCatalog WithCantonParameters(TaxYearCatalog catalog, Func<IReadOnlyList<CatalogParameter>, IReadOnlyList<CatalogParameter>> change) =>
        catalog with { Parameters = catalog.Parameters.ToDictionary(entry => entry.Key, entry => entry.Key == "be" ? change(entry.Value) : entry.Value) };

    private static RuleEvaluation Evaluation(params ResultLine[] lines) => new("testabzug", lines, []);

    private static ResultLine NeedsCheck(ResultLine line, string field, Scope scope) =>
        line with { Status = Applicability.NeedsCheck, OpenAnswers = [new OpenAnswer(field, scope)] };

    private static Calculation Sum(params (string Name, decimal Value)[] values) =>
        new("summe", [.. values.Select(value => new CalculationValue(value.Name, value.Value, Unit.Chf))]);

    private List<string> Check(string id, RuleEvaluation evaluation, TaxpayerProfile? profile = null, TaxYearCatalog? catalog = null)
    {
        var rule = new DelegateRule(id, ["household.persons", "person.employment", "person.age"], [CantonMax, FederalMax], (_, _) => evaluation);
        return [.. RuleContract.Check(rule, evaluation, profile ?? Profile, workspace.Parameters(), catalog ?? workspace.Export())];
    }
}
