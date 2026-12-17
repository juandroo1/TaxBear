using AngleSharp.Dom;

using Bunit;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Tests.Questionnaire;

using static TaxBear.Web.Tests.Evaluation.EvaluationModels;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>
/// Die Auswertung auf der Seite (AK-3.1 bis AK-3.5; Entscheidungsprotokoll vom 2026-12-14, Task 4.1), an einer erfundenen
/// Auswertung: Kopf, Gruppen, Ergebniskarten mit Spalten, offenen Punkten und zugeklappten Angaben, Tipps.
/// </summary>
public sealed class EvaluationViewTests : QuestionnaireTestContext
{
    [Fact]
    public void Head_names_the_tax_year_and_that_TaxBear_is_no_tax_advice()
    {
        var view = RenderView(new TaxEvaluation(2026, [], []));

        Assert.Equal("Deine Auswertung", view.Find("h2").TextContent);
        Assert.Equal(
            [
                "Diese Auswertung gilt für das Steuerjahr 2026 (Steuererklärung 2027).",
                "TaxBear ist keine Steuerberatung. Die Auswertung zeigt, welche Abzüge nach deinen Antworten in Frage kommen. Ob und wie viel du abziehen kannst, entscheidet die Steuerverwaltung abschliessend.",
                "Kanton steht für die Kantons- und Gemeindesteuern des Kantons Bern, Bund für die direkte Bundessteuer.",
                "Nach deinen Antworten kommt kein Abzug in Frage.",
            ],
            view.FindAll("section.evaluation > p").Select(p => p.TextContent));
        Assert.Contains("notice", view.FindAll("section.evaluation > p")[1].ClassList);
        Assert.Empty(view.FindAll("section.result-group"));

        // Ohne Ergebnisse bleibt nur «Abzug fehlt» (Task 5.2).
        Assert.Equal(["Fehlt ein Abzug?"], view.FindAll("h3").Select(h3 => h3.TextContent));
        Assert.Equal(["Abzug fehlt"], view.FindAll("button").Select(button => button.TextContent));
    }

    /// <summary>Die Checkliste zum Drucken gibt es nur mit Abzügen oder Tipps; zurück aus ihr hat der Knopf den Fokus (Task 4.2).</summary>
    [Fact]
    public void The_checklist_button_comes_with_results_and_gets_the_focus_back()
    {
        var opened = 0;
        var tipOnly = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], [])]);

        var view = RenderView(One(Card("a")), focusChecklistButton: true, onChecklist: () => opened++);

        var button = view.Find(".checklist-open button");
        Assert.Equal("Checkliste zum Drucken", button.TextContent);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(button);
        Assert.DoesNotContain(view.FindAll("p"), p => p.TextContent == "Nach deinen Antworten kommt kein Abzug in Frage.");

        button.Click();

        Assert.Equal(1, opened);
        Assert.Single(RenderView(tipOnly).FindAll(".checklist-open button"));
    }

    [Fact]
    public void Groups_come_in_order_with_their_explanation()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [
                new CardGroup(ResultGroup.Likely, [Card("a"), Card("b")]),
                new CardGroup(ResultGroup.NeedsCheck, [Card("c", ResultGroup.NeedsCheck)]),
                new CardGroup(ResultGroup.Automatic, [Card("d", ResultGroup.Automatic)]),
            ],
            [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], [])]));

        Assert.Equal(
            ["Wahrscheinlich möglich", "Bitte prüfen", "Erhältst du automatisch", "Tipp fürs nächste Jahr", "Fehlt ein Abzug?"],
            view.FindAll("h3").Select(h3 => h3.TextContent));
        Assert.Equal(["Titel a", "Titel b", "Titel c", "Titel d", "Säule 3a"], view.FindAll("h4").Select(h4 => h4.TextContent));
        Assert.Equal(
            "Nach deinen Antworten sind die Bedingungen erfüllt. Diese Abzüge machst du in der Steuererklärung selbst geltend, z. B. mit Beträgen und Belegen oder mit Angaben zu deinen Kindern.",
            view.Find("#gruppe-wahrscheinlich + p").TextContent);
        Assert.Equal("Bei diesen Abzügen ist nach deinen Antworten etwas offen. Was du prüfen solltest, steht beim Abzug.", view.Find("#gruppe-pruefen + p").TextContent);
        Assert.Equal("Diese Abzüge gewährt die Steuerverwaltung laut Quelle von sich aus. Sie stehen hier zur Information.", view.Find("#gruppe-automatisch + p").TextContent);
        Assert.Equal("Diese Möglichkeiten wirken erst in einem späteren Steuerjahr.", view.Find("#gruppe-tipps + p").TextContent);
        Assert.Equal(["Zahle früher ein."], view.FindAll(".tip-list li").Select(li => li.TextContent));
        Assert.DoesNotContain(view.FindAll("p"), p => p.TextContent == "Nach deinen Antworten kommt kein Abzug in Frage.");
    }

    /// <summary>Die Quellen einer Tippkarte stehen in einem zugeklappten Bereich «Quellen», wie auf den Ergebniskarten (Task 4.1b).</summary>
    [Fact]
    public void Tip_cards_show_their_sources_collapsed()
    {
        var sources = new[]
        {
            new SourceView(new CatalogSource("ch-ks", "Kreisschreiben 18a", "ESTV", "Stand 2025", "https://example.org/ks18a"), ["Ziffer 3", "Ziffer 5.1"]),
            new SourceView(new CatalogSource("be-a", "TaxInfo Säule 3a", "Steuerverwaltung", "Fassung 2026", "https://example.org/taxinfo"), ["Ziffer 1"]),
        };
        var evaluation = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], sources)]);

        var card = RenderView(evaluation).Find("#gruppe-tipps ~ .result-card");

        var details = card.QuerySelector("details.result-details")!;
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Quellen", details.QuerySelector("summary")!.TextContent);
        Assert.Equal("Die Links öffnen die offiziellen Quellen in einem neuen Tab.", details.QuerySelector("p.statement-note")!.TextContent);
        var links = details.QuerySelectorAll(".source-list a");
        Assert.Equal(["Kreisschreiben 18a", "TaxInfo Säule 3a"], links.Select(link => link.TextContent));
        Assert.Equal(["https://example.org/ks18a", "https://example.org/taxinfo"], links.Select(link => link.GetAttribute("href")));
        Assert.All(links, link =>
        {
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
        });
        Assert.Equal(["Stand 2025", "Ziffer 3; Ziffer 5.1", "Fassung 2026", "Ziffer 1"], details.QuerySelectorAll(".source-meta").Select(span => span.TextContent));
    }

    [Fact]
    public void Tip_cards_without_sources_have_no_sources_area()
    {
        var evaluation = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], [])]);

        Assert.Empty(RenderView(evaluation).FindAll("details"));
    }

    [Fact]
    public void Tips_name_the_person_when_there_are_two()
    {
        var evaluation = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(2), Text("Zahle früher ein."))], [])]);

        Assert.Equal(["Person 2: Zahle früher ein."], RenderView(evaluation, labelsPersons: true).FindAll(".tip-list li").Select(li => li.TextContent));
    }

    [Fact]
    public void A_card_shows_both_columns_with_status_and_amounts()
    {
        var card = Card("a") with
        {
            Summary = Text("Kurz erklärt."),
            Scopes =
            [
                Block(
                    Scope.Person(1),
                    Row(
                        TaxKind.Income,
                        new ResultCell([Be], Applicability.Likely, 7258, 7258, new ResolvedText([TextSegment.Literal("Ohne Pensionskasse: "), TextSegment.Of(new DisplayValue(20, null, Unit.Percent))])),
                        new ResultCell([Ch], Applicability.NeedsCheck, 1234.5m, 1000, null))),
            ],
        };

        var view = RenderView(One(card));

        Assert.Equal("Kurz erklärt.", view.Find(".result-summary").TextContent);
        var cells = view.FindAll(".result-cell");
        Assert.Equal(["Kanton|Wahrscheinlich möglich|Abziehbar=CHF 7'258|Berechnung=Ohne Pensionskasse: 20 Prozent", "Bund|Bitte prüfen|Abziehbar=CHF 1'000|Höchstbetrag=CHF 1'234.50"], cells.Select(Describe));
        Assert.Contains("result-cells-two", view.Find(".result-cells").ClassList);
        Assert.Contains("result-cell-likely", cells[0].ClassList);
        Assert.Contains("result-cell-needs-check", cells[1].ClassList);
        Assert.Empty(view.FindAll(".result-scope h5"));
        Assert.Empty(view.FindAll(".result-row-label"));
        Assert.Empty(view.FindAll(".result-notes"));
    }

    [Fact]
    public void A_shared_column_and_the_wealth_row_are_labelled()
    {
        var card = Card("a") with
        {
            Scopes =
            [
                Block(
                    Scope.Child(2),
                    Row(TaxKind.Income, new ResultCell([Be, Ch], Applicability.Automatic, 3400, 3400, null)),
                    Row(TaxKind.Wealth, new ResultCell([Be], Applicability.NotApplicable, null, null, null))),
            ],
        };

        var view = RenderView(One(card));

        Assert.Equal(["Kind 2"], view.FindAll(".result-scope h5").Select(h5 => h5.TextContent));
        Assert.Equal(["Einkommen", "Vermögen"], view.FindAll(".result-row-label").Select(p => p.TextContent));
        Assert.Equal(["Kanton und Bund|Automatisch|Abziehbar=CHF 3'400", "Kanton|Nicht erfüllt"], view.FindAll(".result-cell").Select(Describe));
        Assert.All(view.FindAll(".result-cells"), cells => Assert.DoesNotContain("result-cells-two", cells.ClassList));
    }

    [Fact]
    public void Persons_are_named_only_when_there_are_two()
    {
        var card = Card("a") with { Scopes = [Block(Scope.Person(1), Row(TaxKind.Income, new ResultCell([Be], Applicability.Likely, null, null, null)))] };

        Assert.Empty(RenderView(One(card)).FindAll(".result-scope h5"));
        Assert.Equal(["Person 1"], RenderView(One(card), labelsPersons: true).FindAll(".result-scope h5").Select(h5 => h5.TextContent));
    }

    [Fact]
    public void Notes_show_differences_one_jurisdiction_and_drafts()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [
                new CardGroup(
                    ResultGroup.Likely,
                    [
                        Card("a") with { ShowsDifference = true },
                        Card("b") with { ShowsDifference = true, OnlyJurisdiction = Be },
                        Card("c") with { ShowsDifference = true, OnlyJurisdiction = Ch, Deduction = Deduction("c", verified: false) },
                    ]),
            ],
            []));

        Assert.Equal(
            ["Kanton und Bund unterschiedlich", "Nur Kanton|Kanton und Bund unterschiedlich", "Nur Bund|Kanton und Bund unterschiedlich|Nicht geprüft"],
            view.FindAll(".result-card").Select(card => string.Join("|", card.QuerySelectorAll(".result-notes li").Select(li => li.TextContent))));
        Assert.Equal(["result-note", "result-note-demo"], view.FindAll(".result-notes li")[^1].ClassList);
    }

    /// <summary>Spec 002, AK-1.2: Auch eine Tippkarte trägt «Nicht geprüft», wenn ihr Eintrag nicht verifiziert ist.</summary>
    [Fact]
    public void Tip_cards_say_not_checked_only_when_unverified()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [],
            [
                new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], []),
                new TipCard(Deduction("f", verified: false), Text("Einkauf"), [new TipView(Scope.Person(1), Text("Kaufe ein."))], []),
            ]));

        var cards = view.FindAll("#gruppe-tipps ~ .result-card");
        Assert.Equal(2, cards.Count);
        Assert.Empty(cards[0].QuerySelectorAll(".result-notes"));
        var note = Assert.Single(cards[1].QuerySelectorAll("h4 + .result-notes li"));
        Assert.Equal("Nicht geprüft", note.TextContent);
        Assert.Equal(["result-note", "result-note-demo"], note.ClassList);
    }

    [Fact]
    public void Open_points_list_the_texts_and_lead_to_the_question()
    {
        var question = Question("schuldzinsen", "household.debt_interest", "Hast du Schuldzinsen?");
        var card = new VisibleCard(new FlowCard(new CatalogQuestionCard("uebriges", new CatalogText("Übriges")), ScopeKind.Household, [question], []), Scope.Household, [question]);
        var employment = Question("erwerb", "person.employment", "Bist du erwerbstätig?");
        var personCard = new VisibleCard(new FlowCard(new CatalogQuestionCard("erwerb", new CatalogText("Erwerb")), ScopeKind.Person, [employment], []), Scope.Person(2), [employment]);
        var result = Card("a", ResultGroup.NeedsCheck) with
        {
            Scopes =
            [
                Block(Scope.Child(1), Row(TaxKind.Income, new ResultCell([Be], Applicability.NeedsCheck, null, null, null))) with
                {
                    Messages = [new MessageView("pruefen", [], Text("Prüfe den Beleg.")), new MessageView("kanton", [Be], Text("Frag die Gemeinde."))],
                    OpenAnswers =
                    [
                        new OpenAnswerView(new OpenAnswer("household.debt_interest", Scope.Household), card, question),
                        new OpenAnswerView(new OpenAnswer("person.employment", Scope.Person(2)), personCard, employment),
                        new OpenAnswerView(new OpenAnswer("household.medical_costs", Scope.Household), null, null),
                    ],
                },
            ],
        };
        var keys = new List<string>();

        var view = RenderView(One(result), labelsPersons: true, onChange: keys.Add);

        Assert.Equal(["Prüfe den Beleg.", "Kanton: Frag die Gemeinde."], view.FindAll(".open-points li").Select(li => li.TextContent));
        var answers = view.FindAll(".open-answer");
        Assert.Equal(2, answers.Count);
        Assert.StartsWith("Deine Antwort «Weiss nicht» auf: Hast du Schuldzinsen?", answers[0].TextContent.Trim(), StringComparison.Ordinal);
        Assert.StartsWith("Deine Antwort «Weiss nicht» auf: Person 2: Bist du erwerbstätig?", answers[1].TextContent.Trim(), StringComparison.Ordinal);
        var buttons = view.FindAll(".open-answer button");
        Assert.Equal(["Antwort ändern: Hast du Schuldzinsen?", "Antwort ändern: Person 2: Bist du erwerbstätig?"], buttons.Select(button => button.GetAttribute("aria-label")));
        Assert.All(buttons, button => Assert.Equal("Ändern", button.TextContent));

        buttons[1].Click();

        Assert.Equal(["erwerb@person:2"], keys);
    }

    [Fact]
    public void Details_are_collapsed_and_hold_conditions_documents_locations_item_and_sources()
    {
        var card = Card("a") with
        {
            Conditions =
            [
                new StatementView(Text("Du bist angestellt."), StatementNote.None, []),
                new StatementView(Text("Höchstens 3 Jahre."), StatementNote.Only, [Be]),
                new StatementView(Text("Die Kosten sind belegt."), StatementNote.OneSided, [Ch]),
            ],
            Documents = [new StatementView(Text("Lohnausweis."), StatementNote.Jurisdiction, [Ch])],
            Location = new LocationView(Text("Berufskosten > Fahrkosten"), Text("Formular 6, Ziffer 6.1"), 2025, true),
            Taxme = new TaxmeView(
                Text("Berufskosten > Auswärtige Verpflegung"),
                Text("Abschnitte «Auswärtige Verpflegung (Normalfall)» und «Auswärtige Verpflegung (Verbilligung)»"),
                2025,
                true),
            AssessmentItem = new CatalogAssessmentItem("6.1", "be-a", "S. 2"),
            Sources =
            [
                new SourceView(new CatalogSource("be-a", "Wegleitung 2025", "Steuerverwaltung", "Steuerjahr 2025", "https://example.org/wegleitung"), ["S. 10", "S. 20"]),
                new SourceView(new CatalogSource("ch-b", "DBG", "Bund", "Stand 2026", "https://example.org/dbg"), ["Art. 26"]),
            ],
        };

        var view = RenderView(One(card));

        var details = view.Find("details.result-details");
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Bedingungen, Belege und Quellen", details.QuerySelector("summary")!.TextContent);
        Assert.Equal(
            ["Bedingungen", "Belege", "Ort in der Steuererklärung", "Ort in TaxMe-Online", "Ziffer in der Veranlagungsverfügung", "Quellen"],
            details.QuerySelectorAll("h5").Select(h5 => h5.TextContent));
        Assert.Equal(
            ["Du bist angestellt.", "Nur Kanton: Höchstens 3 Jahre.", "Die Kosten sind belegt. Steht nur in Quellen des Bundes."],
            details.QuerySelectorAll("h5 + .statement-list")[0].QuerySelectorAll("li").Select(Normalized));
        Assert.Equal(["Bund: Lohnausweis."], details.QuerySelectorAll("h5 + .statement-list")[1].QuerySelectorAll("li").Select(Normalized));
        var locations = details.QuerySelectorAll(".location");
        Assert.Equal(["Berufskosten > Fahrkosten", "Formular 6, Ziffer 6.1", "gemäss Wegleitung 2025"], locations[0].QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Equal(
            [
                "Berufskosten > Auswärtige Verpflegung",
                "Abschnitte «Auswärtige Verpflegung (Normalfall)» und «Auswärtige Verpflegung (Verbilligung)»",
                "gemäss TaxMe-Online 2025",
            ],
            locations[1].QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Equal("gemäss TaxMe-Online 2025", locations[1].QuerySelector("li.statement-note")!.TextContent);
        Assert.Equal("6.1", details.QuerySelector("h5 + p:not(.statement-note)")!.TextContent);
        Assert.Contains(details.QuerySelectorAll("p"), p => p.TextContent == "Die Links öffnen die offiziellen Quellen in einem neuen Tab.");

        var links = details.QuerySelectorAll(".source-list a");
        Assert.Equal(["Wegleitung 2025", "DBG"], links.Select(link => link.TextContent));
        Assert.Equal(["https://example.org/wegleitung", "https://example.org/dbg"], links.Select(link => link.GetAttribute("href")));
        Assert.All(links, link =>
        {
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
        });
        Assert.Equal(["Steuerjahr 2025", "S. 10; S. 20", "Stand 2026", "Art. 26"], details.QuerySelectorAll(".source-meta").Select(span => span.TextContent));
    }

    [Fact]
    public void The_current_guide_needs_no_note_and_empty_parts_are_left_out()
    {
        var card = Card("a") with { Location = new LocationView(Text("Abzüge"), null, 2026, false) };

        var details = RenderView(One(card)).Find("details.result-details");

        Assert.Equal(["Ort in der Steuererklärung"], details.QuerySelectorAll("h5").Select(h5 => h5.TextContent));
        Assert.Equal(["Abzüge"], details.QuerySelectorAll(".location li").Select(li => li.TextContent));
    }

    [Fact]
    public void The_current_taxme_needs_no_note_and_the_detail_is_optional()
    {
        var card = Card("a") with { Taxme = new TaxmeView(Text("Abzüge > Spenden"), null, 2026, false) };

        var details = RenderView(One(card)).Find("details.result-details");

        Assert.Equal(["Ort in TaxMe-Online"], details.QuerySelectorAll("h5").Select(h5 => h5.TextContent));
        Assert.Equal(["Abzüge > Spenden"], details.QuerySelectorAll(".location li").Select(li => li.TextContent));
    }

    [Fact]
    public void The_checklist_shows_its_items_in_the_details()
    {
        var card = Card("checkliste") with
        {
            Items =
            [
                new ChecklistItemView(
                    "fahrzeug",
                    Text("Fahrzeug"),
                    Text("Kosten des Geschäftsfahrzeugs."),
                    StatementNote.None,
                    [],
                    [new StatementView(Text("Mit Fahrtenkontrolle."), StatementNote.None, [])],
                    [new StatementView(Text("Rechnungen."), StatementNote.None, [])]),
                new ChecklistItemView("nur-bund", Text("Nur Bund"), Text("Steht nur beim Bund."), StatementNote.OneSided, [Ch], [], []),
            ],
        };

        var items = RenderView(One(card)).FindAll(".checklist-items > li");

        Assert.Equal(["Fahrzeug", "Nur Bund"], items.Select(item => item.QuerySelector(".checklist-title")!.TextContent));
        Assert.Equal("Kosten des Geschäftsfahrzeugs.", Normalized(items[0].QuerySelectorAll("p")[1]));
        Assert.Equal(["Mit Fahrtenkontrolle.", "Rechnungen."], items[0].QuerySelectorAll(".statement-list li").Select(Normalized));
        Assert.Equal("Belege", items[0].QuerySelector(".checklist-documents")!.TextContent);
        Assert.Equal("Steht nur beim Bund. Steht nur in Quellen des Bundes.", Normalized(items[1].QuerySelectorAll("p")[1]));
    }

    [Fact]
    public void The_heading_gets_the_focus_when_asked()
    {
        var view = RenderView(new TaxEvaluation(2026, [], []), focusHeading: true);

        LastFocus().Arguments[0].ShouldBeElementReferenceTo(view.Find("h2"));
    }

    private IRenderedComponent<EvaluationView> RenderView(
        TaxEvaluation evaluation,
        bool labelsPersons = false,
        bool focusHeading = false,
        Action<string>? onChange = null,
        bool focusChecklistButton = false,
        Action? onChecklist = null) =>
        Render<EvaluationView>(parameters => parameters
            .Add(view => view.Evaluation, evaluation)
            .Add(view => view.LabelsPersons, labelsPersons)
            .Add(view => view.FocusHeading, focusHeading)
            .Add(view => view.OnChange, onChange ?? (_ => { }))
            .Add(view => view.FocusChecklistButton, focusChecklistButton)
            .Add(view => view.OnChecklist, onChecklist ?? (() => { })));
}
