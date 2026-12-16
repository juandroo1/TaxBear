using System.Text.Json;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Evaluation;

/// <summary>
/// Aufbau der Auswertung an einem erfundenen Katalog (Entscheidungsprotokoll vom 2026-12-14, Task 4.1): Gruppen,
/// Reihenfolge, Spalten für Kanton und Bund, Vermögen, Bezüge, offene Punkte, Angaben, Checkliste, Tipps und Quellen.
/// </summary>
public sealed class EvaluationBuilderTests
{
    private static readonly JurisdictionId Be = JurisdictionId.Be;
    private static readonly JurisdictionId Ch = JurisdictionId.Ch;
    private static readonly TaxYearCatalog TestCatalog = Catalog();
    private static readonly TaxYearParameters Parameters = TaxYearParameters.From(TestCatalog);
    private static readonly QuestionFlow Flow = Compile();

    [Fact]
    public void Group_follows_the_strongest_status()
    {
        Assert.Equal(ResultGroup.NeedsCheck, EvaluationBuilder.GroupOf([Line(Be, Applicability.Likely), Line(Ch, Applicability.NeedsCheck)]));
        Assert.Equal(ResultGroup.NeedsCheck, EvaluationBuilder.GroupOf([Line(Be, Applicability.Automatic), Line(Ch, Applicability.NeedsCheck)]));
        Assert.Equal(ResultGroup.Likely, EvaluationBuilder.GroupOf([Line(Be, Applicability.Automatic), Line(Ch, Applicability.Likely)]));
        Assert.Equal(ResultGroup.Likely, EvaluationBuilder.GroupOf([Line(Be, Applicability.Likely), Line(Ch, Applicability.NotApplicable)]));
        Assert.Equal(ResultGroup.Automatic, EvaluationBuilder.GroupOf([Line(Be, Applicability.Automatic), Line(Ch, Applicability.NotOffered)]));
        Assert.Null(EvaluationBuilder.GroupOf([Line(Be, Applicability.NotApplicable), Line(Ch, Applicability.NotOffered)]));
        Assert.Null(EvaluationBuilder.GroupOf([]));
    }

    [Fact]
    public void Cards_keep_the_catalog_order_within_their_groups()
    {
        var evaluation = Build(
            Rule("automatisch", Line(Be, Applicability.Automatic), Line(Ch, Applicability.Automatic)),
            Rule("vermoegen", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)),
            Rule("unterschied", Line(Be, Applicability.NotApplicable), Line(Ch, Applicability.NotApplicable)),
            Rule("gleich", Line(Be, Applicability.NeedsCheck), Line(Ch, Applicability.Likely)),
            Rule("nur-kanton", Line(Be, Applicability.Likely), Line(Ch, Applicability.NotOffered)));

        Assert.Equal(
            ["Likely: nur-kanton, vermoegen", "NeedsCheck: gleich", "Automatic: automatisch"],
            evaluation.Groups.Select(group => $"{group.Group}: {string.Join(", ", group.Cards.Select(card => card.Id))}"));
        Assert.All(evaluation.Groups, group => Assert.All(group.Cards, card => Assert.Equal(group.Group, card.Group)));
        Assert.Empty(evaluation.Tips);
        Assert.Equal(2026, evaluation.TaxYear);
    }

    [Fact]
    public void Without_applicable_lines_there_is_nothing_to_show()
    {
        var evaluation = Build(
            Rule("gleich", Line(Be, Applicability.NotApplicable), Line(Ch, Applicability.NotApplicable)),
            Rule("nur-kanton", Line(Be, Applicability.NotApplicable), Line(Ch, Applicability.NotOffered)));

        Assert.Empty(evaluation.Groups);
        Assert.False(evaluation.HasResults);
    }

    [Fact]
    public void Results_of_rules_without_catalog_entry_are_left_out()
    {
        // Im öffentlichen Katalog fehlen unverifizierte Abzüge; ihre Regeln laufen trotzdem.
        var evaluation = Build(Rule("unbekannt", Line(Be, Applicability.Likely)), Rule("gleich", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)));

        Assert.Equal(["gleich"], evaluation.Groups.SelectMany(group => group.Cards).Select(card => card.Id));
    }

    [Fact]
    public void Identical_lines_share_one_column()
    {
        var card = Card(Rule("gleich", Line(Be, Applicability.Likely, 1000, 1000), Line(Ch, Applicability.Likely, 1000, 1000)));

        var row = Assert.Single(Assert.Single(card.Scopes).Rows);
        var cell = Assert.Single(row.Cells);
        Assert.Equal([Be, Ch], cell.Jurisdictions);
        Assert.False(card.ShowsDifference);
        Assert.Null(card.OnlyJurisdiction);
    }

    [Fact]
    public void Different_amounts_give_two_columns_without_note()
    {
        var card = Card(Rule("gleich", Line(Ch, Applicability.Likely, 800, 800), Line(Be, Applicability.Likely, 1000, 1000)));

        var row = Assert.Single(Assert.Single(card.Scopes).Rows);
        Assert.Equal(["be 1000", "ch 800"], row.Cells.Select(cell => $"{string.Join("+", cell.Jurisdictions)} {cell.Deductible}"));
        Assert.False(card.ShowsDifference);
    }

    /// <summary>Schon ein einziger Unterschied trennt die Spalten: Status, Höchstbetrag oder abziehbarer Betrag.</summary>
    [Theory]
    [InlineData("status")]
    [InlineData("limit")]
    [InlineData("deductible")]
    public void One_difference_is_enough_for_two_columns(string difference)
    {
        var be = Line(Be, Applicability.Likely, 1000, 500);
        var ch = difference switch
        {
            "status" => Line(Ch, Applicability.NeedsCheck, 1000, 500),
            "limit" => Line(Ch, Applicability.Likely, 800, 500),
            _ => Line(Ch, Applicability.Likely, 1000, 400),
        };

        var card = Card(Rule("gleich", be, ch));

        Assert.Equal(2, Assert.Single(Assert.Single(card.Scopes).Rows).Cells.Count);
    }

    [Fact]
    public void Different_open_points_give_two_columns()
    {
        var card = Card(Rule(
            "gleich",
            Line(Be, Applicability.NeedsCheck) with { OpenQuestions = [new MessageRef("pruefen")] },
            Line(Ch, Applicability.NeedsCheck)));

        Assert.Equal(2, Assert.Single(Assert.Single(card.Scopes).Rows).Cells.Count);
    }

    [Fact]
    public void The_difference_note_always_gives_two_columns()
    {
        var card = Card(Rule("unterschied", Line(Be, Applicability.Likely, 1000, 1000), Line(Ch, Applicability.Likely, 1000, 1000)));

        Assert.True(card.ShowsDifference);
        Assert.Equal([[Be], [Ch]], Assert.Single(Assert.Single(card.Scopes).Rows).Cells.Select(cell => cell.Jurisdictions));
    }

    [Fact]
    public void A_deduction_of_one_jurisdiction_has_one_column()
    {
        var card = Card(Rule("nur-kanton", Line(Be, Applicability.Likely, 1000), Line(Ch, Applicability.NotOffered)));

        Assert.Equal(Be, card.OnlyJurisdiction);
        Assert.True(card.ShowsDifference);
        Assert.Equal([Be], Assert.Single(Assert.Single(Assert.Single(card.Scopes).Rows).Cells).Jurisdictions);
    }

    [Fact]
    public void Wealth_has_its_own_row_after_the_income()
    {
        var card = Card(Rule(
            "vermoegen",
            Line(Be, Applicability.NeedsCheck, 18000) with { TaxKind = TaxKind.Wealth },
            Line(Ch, Applicability.Likely, 800, 800),
            Line(Be, Applicability.Likely, 1000, 1000)));

        Assert.Equal(
            ["Income: be, ch", "Wealth: be"],
            Assert.Single(card.Scopes).Rows.Select(row => $"{row.TaxKind}: {string.Join(", ", row.Cells.SelectMany(cell => cell.Jurisdictions))}"));
    }

    [Fact]
    public void Scopes_are_sorted_and_scopes_without_results_are_left_out()
    {
        var card = Card(Rule(
            "gleich",
            Line(Be, Applicability.Likely) with { Scope = Scope.SupportedPerson(1) },
            Line(Be, Applicability.Likely) with { Scope = Scope.Child(2) },
            Line(Be, Applicability.NotApplicable) with { Scope = Scope.Child(1) },
            Line(Ch, Applicability.NotApplicable) with { Scope = Scope.Child(1) },
            Line(Be, Applicability.Likely) with { Scope = Scope.Person(2) },
            Line(Ch, Applicability.NotApplicable) with { Scope = Scope.Person(2) },
            Line(Be, Applicability.Likely) with { Scope = Scope.Person(1) }));

        Assert.Equal(["person:1", "person:2", "child:2", "supported_person:1"], card.Scopes.Select(scope => scope.Scope.ToString()));
        Assert.Equal(
            [Applicability.Likely, Applicability.NotApplicable],
            card.Scopes[1].Rows.Single().Cells.Select(cell => cell.Status));
    }

    [Theory]
    [InlineData(1000, 1000, false)]
    [InlineData(1000, 500, true)]
    [InlineData(1000, null, true)]
    [InlineData(null, 500, false)]
    [InlineData(null, null, false)]
    public void The_limit_shows_only_when_it_differs_from_the_deductible(int? limit, int? deductible, bool shows)
    {
        var cell = new ResultCell([Be], Applicability.Likely, limit, deductible, null);

        Assert.Equal(shows, cell.ShowsLimit);
    }

    [Fact]
    public void Messages_appear_once_and_name_the_jurisdictions_they_concern()
    {
        var card = Card(Rule(
            "gleich",
            Line(Be, Applicability.NeedsCheck) with { OpenQuestions = [new MessageRef("pruefen"), new MessageRef("nur_be")] },
            Line(Ch, Applicability.NeedsCheck) with { OpenQuestions = [new MessageRef("pruefen")] }));

        var messages = Assert.Single(card.Scopes).Messages;
        Assert.Equal(["pruefen ", "nur_be be"], messages.Select(message => $"{message.Key} {string.Join("+", message.Jurisdictions)}"));
        Assert.Equal([TextSegment.Literal("Prüfe den Beleg bis "), TextSegment.Of(new DisplayValue(1000, null, Unit.Chf)), TextSegment.Literal(".")], messages[0].Text.Segments);
    }

    [Fact]
    public void Calculations_get_their_values()
    {
        var calculation = new Calculation("weg", [new CalculationValue("prozent", 3, Unit.Percent), new CalculationValue("einkommen", 50000, Unit.Chf)]);
        var card = Card(Rule("unterschied", Line(Be, Applicability.Likely, 1500, 1500) with { Calculation = calculation }, Line(Ch, Applicability.Likely)));

        var cells = Assert.Single(Assert.Single(card.Scopes).Rows).Cells;
        Assert.Equal(
            [
                TextSegment.Of(new DisplayValue(3, null, Unit.Percent)),
                TextSegment.Literal(" von "),
                TextSegment.Of(new DisplayValue(50000, null, Unit.Chf)),
            ],
            cells[0].Calculation!.Segments);
        Assert.Null(cells[1].Calculation);
    }

    [Fact]
    public void Open_answers_lead_to_the_card_with_their_question()
    {
        var debt = new OpenAnswer("household.debt_interest", Scope.Household);
        var employment = new OpenAnswer("person.employment", Scope.Person(2));
        var age = new OpenAnswer("child.age", Scope.Child(1));
        var hidden = new OpenAnswer("household.medical_costs", Scope.Household);
        var card = Card(Rule(
            "gleich",
            Line(Be, Applicability.NeedsCheck) with { OpenAnswers = [debt, employment, age, hidden] },
            Line(Ch, Applicability.NeedsCheck) with { OpenAnswers = [debt] }));

        Assert.Equal(
            ["household.debt_interest: start household schuldzinsen", "person.employment: person person:2 erwerb", "child.age: kind child:1 kind-jahrgang", "household.medical_costs: -"],
            Assert.Single(card.Scopes).OpenAnswers.Select(view =>
                $"{view.Answer.Field}: {(view.Card is { } found ? $"{found.Card.Card.Id} {found.Scope} {view.Question!.Question.Id}" : "-")}"));
    }

    [Fact]
    public void Statements_name_their_jurisdictions()
    {
        var unterschied = Card(Rule("unterschied", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)));
        var gleich = Card(Rule("gleich", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)));

        Assert.Equal(
            ["Only be: Nur so beim Kanton.", "Only ch: Nur so beim Bund.", "OneSided ch: Nur der Bund nennt das."],
            unterschied.Conditions.Select(Describe));
        Assert.Equal(["None : Bedingung für beide."], gleich.Conditions.Select(Describe));

        // Gleichwertige Angaben: gleich lautende einmal, verschieden lautende je mit ihrer Steuerhoheit
        Assert.Equal(["None : Lohnausweis.", "Jurisdiction be: Beleg bis 1000.", "Jurisdiction ch: Beleg bis 800."], gleich.Documents.Select(Describe));
    }

    [Fact]
    public void The_location_names_an_earlier_guide()
    {
        var earlier = Card(Rule("gleich", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely))).Location!;
        var current = Card(Rule("nur-kanton", Line(Be, Applicability.Likely))).Location!;

        Assert.True(earlier.FromEarlierGuide);
        Assert.Equal(2025, earlier.GuideYear);
        Assert.Equal([TextSegment.Literal("Ziffer 3.1")], earlier.Section!.Segments);
        Assert.Equal([TextSegment.Literal("Formular 3")], earlier.FormField!.Segments);
        Assert.False(current.FromEarlierGuide);
        Assert.Null(current.FormField);
    }

    /// <summary>AK-3.2, Task 7.6: Der Ort in TaxMe-Online nennt TaxMe-Online des Vorjahrs, solange es für das Steuerjahr fehlt.</summary>
    [Fact]
    public void The_taxme_location_names_an_earlier_version()
    {
        var earlier = Card(Rule("gleich", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely))).Taxme!;
        var current = Card(Rule("nur-kanton", Line(Be, Applicability.Likely))).Taxme!;

        Assert.True(earlier.FromEarlierTaxme);
        Assert.Equal(2025, earlier.TaxmeYear);
        Assert.Equal([TextSegment.Literal("Abzüge > Gleich")], earlier.Path.Segments);
        Assert.Equal([TextSegment.Literal("Abschnitt Gleich")], earlier.Detail!.Segments);
        Assert.False(current.FromEarlierTaxme);
        Assert.Equal(2026, current.TaxmeYear);
        Assert.Null(current.Detail);
    }

    [Fact]
    public void Without_taxme_location_the_card_has_none()
    {
        var card = Card(Rule("unterschied", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)));

        Assert.Null(card.Taxme);
        Assert.DoesNotContain(card.Sources, source => source.Source.Id == "be-e");
    }

    [Fact]
    public void Sources_follow_the_register_with_every_locator_once()
    {
        var card = Card(Rule(
            "gleich",
            Line(Be, Applicability.Likely) with { UsedParameters = [ParameterRef.Parse("be:abzug.max"), ParameterRef.Parse("be:abzug.prozent")] },
            Line(Ch, Applicability.Likely) with { UsedParameters = [ParameterRef.Parse("ch:abzug.max")] }));

        Assert.Equal(
            [
                "be-a: Art. 1, Ziffer 1",
                "ch-b: Art. 1, Art. 2, Art. 10",
                "be-c: Ziffer 3, Ziffer 5, Ziffer 6",
                "be-d: S. 10, S. 20",
                "be-e: Seite «Gleich»",
            ],
            card.Sources.Select(source => $"{source.Source.Id}: {string.Join(", ", source.Locators)}"));
    }

    [Fact]
    public void Sources_of_hidden_scopes_and_items_are_left_out()
    {
        var card = Card(Rule(
            "nur-kanton",
            Line(Be, Applicability.Likely),
            Line(Be, Applicability.NotApplicable) with { Scope = Scope.Person(2), UsedParameters = [ParameterRef.Parse("be:abzug.prozent")] }));

        Assert.Equal(["be-a: Art. 3", "be-d: S. 11", "be-e: Seite «Stammdaten»"], card.Sources.Select(source => $"{source.Source.Id}: {string.Join(", ", source.Locators)}"));
    }

    [Fact]
    public void The_checklist_shows_its_items_with_their_notes()
    {
        var card = Card(Rule(
            "checkliste",
            Line(Be, Applicability.Likely),
            Line(Ch, Applicability.Likely),
            Line(Be, Applicability.NeedsCheck) with { Scope = Scope.Person(2), OpenQuestions = [new MessageRef("hinweis_personengesellschaft")] },
            Line(Ch, Applicability.NeedsCheck) with { Scope = Scope.Person(2), OpenQuestions = [new MessageRef("hinweis_personengesellschaft")] }));

        Assert.Equal(["fahrzeug None ", "nur-bund OneSided ch"], card.Items.Select(item => $"{item.Id} {item.Note} {string.Join("+", item.Jurisdictions)}"));
        Assert.Equal(["None : Fahrtenkontrolle."], card.Items[0].Details.Select(Describe));
        Assert.Equal(["None : Rechnungen."], card.Items[0].Documents.Select(Describe));
        Assert.Equal(["hinweis_personengesellschaft"], card.Scopes[1].Messages.Select(message => message.Key));
        Assert.Contains(card.Sources, source => source.Source.Id == "ch-b" && source.Locators.Contains("Art. 30"));
    }

    [Fact]
    public void The_checklist_shows_only_the_hints_when_every_person_gets_one()
    {
        var hint = new List<MessageRef> { new("hinweis_personengesellschaft") };
        var card = Card(Rule(
            "checkliste",
            Line(Be, Applicability.NeedsCheck) with { OpenQuestions = hint },
            Line(Ch, Applicability.NeedsCheck) with { OpenQuestions = hint },
            Line(Be, Applicability.NotApplicable) with { Scope = Scope.Person(2) },
            Line(Ch, Applicability.NotApplicable) with { Scope = Scope.Person(2) }));

        Assert.Empty(card.Items);
        Assert.Equal(["hinweis_personengesellschaft"], Assert.Single(card.Scopes).Messages.Select(message => message.Key));
        Assert.DoesNotContain(card.Sources, source => source.Locators.Contains("Art. 30"));
    }

    [Fact]
    public void Tips_get_their_texts_in_scope_order()
    {
        var evaluation = Build(new RuleEvaluation(
            "tipp",
            [Line(Be, Applicability.NotApplicable)],
            [new Tip(new MessageRef("tipp_3a"), Scope.Person(2)), new Tip(new MessageRef("tipp_3a"), Scope.Person(1))]));

        Assert.Empty(evaluation.Groups);
        Assert.True(evaluation.HasResults);
        var tips = Assert.Single(evaluation.Tips);
        Assert.Equal("tipp", tips.Deduction.Id);
        Assert.Equal([TextSegment.Literal("tipp")], tips.Title.Segments);
        Assert.Equal(["person:1", "person:2"], tips.Tips.Select(tip => tip.Scope.ToString()));
        Assert.Equal(
            [TextSegment.Literal("Zahle bis "), TextSegment.Of(new DisplayValue(800, null, Unit.Chf)), TextSegment.Literal(" ein.")],
            tips.Tips[0].Text.Segments);
    }

    /// <summary>Die Quellen einer Tippkarte: die der Tipps und der Parameter in ihren Texten, in der Reihenfolge des Registers.</summary>
    [Fact]
    public void Tip_cards_name_the_sources_of_their_tips()
    {
        var evaluation = Build(new RuleEvaluation(
            "tipp",
            [Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely)],
            [new Tip(new MessageRef("tipp_spaeter"), Scope.Person(1)), new Tip(new MessageRef("tipp_3a"), Scope.Person(1))]));

        var tips = Assert.Single(evaluation.Tips);
        Assert.Equal([TextSegment.Literal("Später.")], tips.Tips[0].Text.Segments);
        Assert.Equal(TextSegment.Literal("Zahle bis "), tips.Tips[1].Text.Segments[0]);
        Assert.Equal(["be-a: Ziffer 8", "ch-b: Art. 2", "be-c: Ziffer 7"], tips.Sources.Select(Describe));

        // Die Karte desselben Abzugs nennt die Quellen der Tipps nicht.
        var card = Assert.Single(Assert.Single(evaluation.Groups).Cards);
        Assert.Equal(["be-a: Art. 1", "ch-b: Art. 1"], card.Sources.Select(Describe));
    }

    /// <summary>Ein Schlüssel ohne Tipp im Katalog, z. B. ein Text aus <c>messages</c>, ergibt keinen Tipp.</summary>
    [Fact]
    public void Tips_without_a_text_under_tips_are_left_out()
    {
        var evaluation = Build(new RuleEvaluation(
            "tipp",
            [Line(Be, Applicability.NotApplicable)],
            [new Tip(new MessageRef("pruefen"), Scope.Person(1)), new Tip(new MessageRef("unbekannt"), Scope.Person(1))]));

        Assert.Empty(evaluation.Tips);
        Assert.False(evaluation.HasResults);
    }

    private static string Describe(SourceView source) => $"{source.Source.Id}: {string.Join(", ", source.Locators)}";

    [Fact]
    public void The_rules_run_with_the_profile_of_the_walk()
    {
        var walk = Walk();
        var rule = new RecordingRule();

        var evaluation = EvaluationBuilder.Build(TestCatalog, Parameters, walk, [rule]);

        Assert.Same(walk.Profile, rule.Profile);
        Assert.Equal(["gleich"], evaluation.Groups.SelectMany(group => group.Cards).Select(card => card.Id));
    }

    [Fact]
    public void Texts_come_in_the_chosen_language()
    {
        var card = EvaluationBuilder.Build(
            TestCatalog,
            Parameters,
            Walk(),
            [Rule("gleich", Line(Be, Applicability.Likely), Line(Ch, Applicability.Likely))],
            text => text.Fr ?? text.De).Groups.Single().Cards.Single();

        Assert.Equal([TextSegment.Literal("Même déduction")], card.Title.Segments);
        Assert.Equal([TextSegment.Literal("Höchstens "), TextSegment.Of(new DisplayValue(1000, null, Unit.Chf)), TextSegment.Literal(".")], card.Summary.Segments);
    }

    private static string Describe(StatementView statement) =>
        $"{statement.Note} {string.Join("+", statement.Jurisdictions)}: {Text(statement.Text)}";

    private static string Text(ResolvedText text) =>
        string.Concat(text.Segments.Select(segment => segment.Kind switch
        {
            SegmentKind.Value => segment.Value.Number?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) ?? segment.Value.Date.ToString(),
            SegmentKind.Missing => "[?]",
            _ => segment.Text,
        }));

    private static DeductionCard Card(RuleEvaluation evaluation) => Build(evaluation).Groups.Single().Cards.Single();

    private static TaxEvaluation Build(params RuleEvaluation[] evaluations) => EvaluationBuilder.Build(TestCatalog, Parameters, Walk(), evaluations);

    private static RuleEvaluation Rule(string id, params ResultLine[] lines) => new(id, lines, []);

    private static ResultLine Line(JurisdictionId jurisdiction, Applicability status, decimal? limit = null, decimal? deductible = null) =>
        new(jurisdiction, TaxKind.Income, Scope.Person(1), status, limit, deductible, null, [], [], []);

    private static QuestionWalk Walk() =>
        Flow.Walk(
            new TaxpayerProfile
            {
                MaritalStatus = Answer.Of(MaritalStatus.Married),
                Persons = [new PersonAnswers(), new PersonAnswers()],
                Children = [new ChildAnswers { BirthYear = Answer.Of(2015) }],
            },
            Parameters);

    private static QuestionFlow Compile()
    {
        var compilation = QuestionFlow.Compile(TestCatalog);
        Assert.Empty(compilation.Issues);
        return compilation.Flow!;
    }

    private sealed class RecordingRule : IDeductionRule
    {
        public TaxpayerProfile? Profile { get; private set; }

        public string Id => "gleich";

        public IReadOnlyCollection<string> InputFields => [];

        public IReadOnlyCollection<ParameterRef> Parameters => [];

        public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters)
        {
            Profile = profile;
            return Rule(Id, Line(Be, Applicability.Likely));
        }
    }

    private static TaxYearCatalog Catalog() =>
        new(
            2026,
            "draft",
            null,
            true,
            "natural_person",
            new Dictionary<string, CatalogJurisdiction> { ["be"] = new(["income", "wealth"]), ["ch"] = new(["income"]) },
            new Dictionary<string, IReadOnlyList<CatalogParameter>>
            {
                ["be"] = [Parameter("abzug.max", "1000", "be-a", "Ziffer 1"), Parameter("abzug.prozent", "3", "be-c", "Ziffer 3", "percent")],
                ["ch"] = [Parameter("abzug.max", "800", "ch-b", "Art. 2")],
            },
            [
                Deduction("gleich", ["be", "ch"]) with
                {
                    Title = new CatalogText("Gleicher Abzug", "Même déduction"),
                    Summary = new CatalogText("Höchstens {be:abzug.max}."),
                    Location = new CatalogLocation(new CatalogText("Ziffer 3.1"), new CatalogText("Formular 3"), 2025, "be-d", "S. 10"),
                    Taxme = new CatalogTaxme(new CatalogText("Abzüge > Gleich"), new CatalogText("Abschnitt Gleich"), 2025, "be-e", "Seite «Gleich»"),
                    AssessmentItem = new CatalogAssessmentItem("3.1", "be-d", "S. 20"),
                    Conditions = [Statement("Bedingung für beide.", null, null, "be-c", "Ziffer 5")],
                    Documents =
                    [
                        Statement("Lohnausweis.", ["be"], "equivalent", "be-c", "Ziffer 6"),
                        Statement("Lohnausweis.", ["ch"], "equivalent", "ch-b", "Art. 10"),
                        Statement("Beleg bis {be:abzug.max}.", ["be"], "equivalent", "be-c", "Ziffer 6"),
                        Statement("Beleg bis {ch:abzug.max}.", ["ch"], "equivalent", "ch-b", "Art. 10"),
                    ],
                    Messages = new Dictionary<string, CatalogText>
                    {
                        ["pruefen"] = new("Prüfe den Beleg bis {be:abzug.max}."),
                        ["nur_be"] = new("Nur beim Kanton offen."),
                    },
                },
                Deduction("unterschied", ["be", "ch"], ["statements"]) with
                {
                    Conditions =
                    [
                        Statement("Nur so beim Kanton.", ["be"], "difference", "be-a", "Art. 4"),
                        Statement("Nur so beim Bund.", ["ch"], "difference", "ch-b", "Art. 4"),
                        Statement("Nur der Bund nennt das.", ["ch"], "one_sided", "ch-b", "Art. 5"),
                    ],
                    Calculations = new Dictionary<string, CatalogText> { ["weg"] = new("{prozent} von {einkommen}") },
                },
                Deduction("nur-kanton", ["be"], ["jurisdictions"], sourceLocator: "Art. 3") with
                {
                    Location = new CatalogLocation(new CatalogText("Ziffer 4"), null, 2026, "be-d", "S. 11"),
                    Taxme = new CatalogTaxme(new CatalogText("Stammdaten"), null, 2026, "be-e", "Seite «Stammdaten»"),
                },
                Deduction("vermoegen", ["be", "ch"], ["tax_kinds"]) with
                {
                    Jurisdictions = new Dictionary<string, CatalogDeductionJurisdiction>
                    {
                        ["be"] = new(["income", "wealth"], false, ["abzug.max"], [new CatalogSourceReference("be-a", "Art. 1")]),
                        ["ch"] = new(["income"], false, ["abzug.max"], [new CatalogSourceReference("ch-b", "Art. 1")]),
                    },
                },
                Deduction("checkliste", ["be", "ch"]) with
                {
                    Type = "checklist",
                    Items =
                    [
                        new CatalogChecklistItem(
                            "fahrzeug",
                            new CatalogText("Fahrzeug"),
                            new CatalogText("Kosten des Geschäftsfahrzeugs."),
                            null,
                            null,
                            [new CatalogSourceReference("ch-b", "Art. 30")],
                            [Statement("Fahrtenkontrolle.", null, null, "ch-b", "Art. 30")],
                            [Statement("Rechnungen.", null, null, "ch-b", "Art. 30")]),
                        new CatalogChecklistItem(
                            "nur-bund",
                            new CatalogText("Nur Bund"),
                            new CatalogText("Steht nur beim Bund."),
                            ["ch"],
                            "one_sided",
                            [new CatalogSourceReference("ch-b", "Art. 31")],
                            null,
                            null),
                    ],
                    Messages = new Dictionary<string, CatalogText> { ["hinweis_personengesellschaft"] = new("Bei einer Personengesellschaft …") },
                },
                Deduction("tipp", ["be", "ch"]) with
                {
                    Messages = new Dictionary<string, CatalogText> { ["pruefen"] = new("Prüfe den Beleg.") },
                    Tips = new Dictionary<string, CatalogTip>
                    {
                        ["tipp_3a"] = new(new("Zahle bis {ch:abzug.max} ein."), [new CatalogSourceReference("be-c", "Ziffer 7")]),
                        ["tipp_spaeter"] = new(new("Später."), [new CatalogSourceReference("be-a", "Ziffer 8")]),
                    },
                },
                Deduction("automatisch", ["be", "ch"]),
            ],
            [QuestionCard("start"), QuestionCard("person"), QuestionCard("kind")],
            [
                Question("zivilstand", "start", "choice", "household.marital_status"),
                Question("kinder", "start", "list", "household.children"),
                Question("schuldzinsen", "start", "yes_no", "household.debt_interest"),
                Question("erwerb", "person", "multi_choice", "person.employment", "person"),
                Question("kind-jahrgang", "kind", "year", "child.birth_year", "child"),
            ],
            [],
            [
                new CatalogSource("be-a", "Kanton A", "Steuerverwaltung", "2026", "https://example.org/be-a"),
                new CatalogSource("ch-b", "Bund B", "ESTV", "2026", "https://example.org/ch-b"),
                new CatalogSource("be-c", "Kanton C", "Steuerverwaltung", "2026", "https://example.org/be-c"),
                new CatalogSource("be-d", "Wegleitung", "Steuerverwaltung", "2025", "https://example.org/be-d"),
                new CatalogSource("be-e", "TaxMe-Online", "Steuerverwaltung", "2025", "https://example.org/be-e"),
            ]);

    private static CatalogDeduction Deduction(string id, string[] jurisdictions, string[]? reasons = null, string sourceLocator = "Art. 1") =>
        new(
            id,
            "deduction",
            new CatalogText(id),
            new CatalogText(id),
            "person",
            jurisdictions.ToDictionary(
                jurisdiction => jurisdiction,
                jurisdiction => new CatalogDeductionJurisdiction(
                    ["income"],
                    false,
                    ["abzug.max"],
                    [new CatalogSourceReference(jurisdiction == "be" ? "be-a" : "ch-b", sourceLocator)])),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            false,
            reasons ?? []);

    private static CatalogStatement Statement(string text, string[]? jurisdictions, string? comparison, string source, string locator) =>
        new(new CatalogText(text), jurisdictions, comparison, [new CatalogSourceReference(source, locator)]);

    private static CatalogParameter Parameter(string key, string value, string source, string locator, string unit = "CHF") =>
        new(key, "cap", unit, "person", JsonDocument.Parse(value).RootElement, source, locator, false);

    private static CatalogQuestionCard QuestionCard(string id) => new(id, new CatalogText(id));

    private static CatalogQuestion Question(string id, string card, string type, string target, string? repeat = null) =>
        new(id, card, type, new CatalogText(id), null, target, repeat, null, null, null, null);
}
