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
/// Auswertung: Kopf, Übersicht der Gruppen, Gruppen, Ergebnis- und Tippkarten zum Auf- und Zuklappen mit Kurzfassung,
/// Spalten, offenen Punkten und zugeklappten Angaben (Spec 002, Task 2.6; Plan 002, Abschnitt 3).
/// </summary>
public sealed class EvaluationViewTests : QuestionnaireTestContext
{
    // Zeichen der Gruppen in der Reihenfolge der Auswertung: Klasse und Symbol.
    private static readonly string[] Marks =
    [
        "group-mark|#i-haekchen",
        "group-mark mark-check|#i-frage",
        "group-mark mark-auto|#i-blitz",
        "group-mark mark-tip|#i-gluehbirne",
    ];

    [Fact]
    public void Head_names_the_tax_year_and_that_TaxBear_is_no_tax_advice()
    {
        var view = RenderView(new TaxEvaluation(2026, [], []));

        Assert.Equal(["result-intro", "result-aside", "result-groups"], view.Find("section.evaluation").Children.Select(child => child.ClassName));
        Assert.Equal("Deine Auswertung", view.Find(".result-intro > h2").TextContent);
        var paragraphs = view.FindAll(".result-intro > p");
        Assert.Equal(
            [
                "Diese Auswertung gilt für das Steuerjahr 2026 (Steuererklärung 2027).",
                "TaxBear ist keine Steuerberatung. Die Auswertung zeigt, welche Abzüge nach deinen Antworten in Frage kommen. Ob und wie viel du abziehen kannst, entscheidet die Steuerverwaltung abschliessend.",
                "Kanton steht für die Kantons- und Gemeindesteuern des Kantons Bern, Bund für die direkte Bundessteuer.",
            ],
            paragraphs.Select(p => p.TextContent));
        Assert.Contains("notice", paragraphs[1].ClassList);
        Assert.Equal(["#i-info"], Icons(paragraphs[1]));
        Assert.Equal(["result-jurisdictions"], paragraphs[2].ClassList);
        Assert.Empty(view.FindAll("section.result-group"));

        // Ohne Ergebnisse steht der Satz, wo sonst «Checkliste zum Drucken» steht; eine Übersicht gibt es dann nicht
        // (Plan 002, Entscheidungsprotokoll vom 2026-12-20).
        var empty = Assert.Single(view.Find(".result-aside").Children);
        Assert.Equal(["p", "evaluation-empty", "Nach deinen Antworten kommt kein Abzug in Frage."], [empty.LocalName, empty.ClassName, empty.TextContent]);

        // Ohne Ergebnisse bleibt nur «Abzug fehlt» (Task 5.2).
        Assert.Equal(["Fehlt ein Abzug?"], view.FindAll("h3").Select(h3 => h3.TextContent));
        Assert.Equal(["Abzug fehlt"], view.FindAll("button").Select(button => button.TextContent));
    }

    /// <summary>Die Checkliste zum Drucken gibt es nur mit Abzügen oder Tipps; zurück aus ihr hat der Knopf den Fokus (Task 4.2).</summary>
    [Fact]
    public void The_checklist_button_comes_with_results_and_gets_the_focus_back()
    {
        var opened = 0;
        var tipOnly = new TaxEvaluation(2026, [], [Tip("e")]);

        var view = RenderView(One(Card("a")), focusChecklistButton: true, onChecklist: () => opened++);

        var button = view.Find(".result-aside > .checklist-open > button");
        Assert.Equal("Checkliste zum Drucken", button.TextContent);
        Assert.Equal(["#i-drucker"], Icons(button));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(button);
        Assert.Empty(view.FindAll(".evaluation-empty"));

        button.Click();

        Assert.Equal(1, opened);
        Assert.Single(RenderView(tipOnly).FindAll(".checklist-open button"));
    }

    [Fact]
    public void Groups_come_in_order_with_their_mark_and_explanation()
    {
        var view = RenderView(AllGroups());

        Assert.Equal(
            ["Übersicht", "Wahrscheinlich möglich", "Bitte prüfen", "Erhältst du automatisch", "Tipp fürs nächste Jahr", "Fehlt ein Abzug?"],
            view.FindAll("h3").Select(h3 => h3.TextContent));
        Assert.Equal(["Titel a", "Titel b", "Titel c", "Titel d", "Säule 3a"], view.FindAll("h4").Select(h4 => h4.TextContent));
        var headings = view.FindAll(".result-group > h3");
        Assert.All(headings, heading => Assert.Equal("-1", heading.GetAttribute("tabindex")));
        Assert.Equal(Marks, headings.Select(Mark));
        Assert.Equal(
            "Nach deinen Antworten sind die Bedingungen erfüllt. Diese Abzüge machst du in der Steuererklärung selbst geltend, z. B. mit Beträgen und Belegen oder mit Angaben zu deinen Kindern.",
            view.Find("#gruppe-wahrscheinlich + p.result-group-text").TextContent);
        Assert.Equal("Bei diesen Abzügen ist nach deinen Antworten etwas offen. Was du prüfen solltest, steht beim Abzug.", view.Find("#gruppe-pruefen + p.result-group-text").TextContent);
        Assert.Equal("Diese Abzüge gewährt die Steuerverwaltung laut Quelle von sich aus. Sie stehen hier zur Information.", view.Find("#gruppe-automatisch + p.result-group-text").TextContent);
        Assert.Equal("Diese Möglichkeiten wirken erst in einem späteren Steuerjahr.", view.Find("#gruppe-tipps + p.result-group-text").TextContent);
        Assert.Equal(["Zahle früher ein."], view.FindAll(".tip-list li").Select(li => li.TextContent));
        Assert.Empty(view.FindAll(".evaluation-empty"));
    }

    /// <summary>
    /// Übersicht der Gruppen (AK-3.3): je Gruppe ein Knopf mit Zeichen, Name und Zahl der Einträge, der zum Titel der Gruppe
    /// führt. Es sind Knöpfe, keine Links, damit die Adresse bleibt; scrollen und den Fokus setzen macht evaluation.js.
    /// </summary>
    [Fact]
    public void The_overview_leads_to_every_group_and_counts_its_entries()
    {
        var view = RenderView(AllGroups());

        var overview = view.Find(".result-aside > .checklist-open + .group-overview");
        Assert.Equal("Übersicht", overview.QuerySelector("h3")!.TextContent);
        Assert.Empty(overview.QuerySelectorAll("a"));
        var links = overview.QuerySelectorAll("ul > li > button.group-link").ToList();
        Assert.All(links, link => Assert.Equal("button", link.GetAttribute("type")));
        var targets = links.Select(link => link.GetAttribute("data-target")).ToList();
        Assert.Equal(["gruppe-wahrscheinlich", "gruppe-pruefen", "gruppe-automatisch", "gruppe-tipps"], targets);
        Assert.Equal(targets, view.FindAll(".result-group > h3").Select(h3 => h3.Id));
        Assert.Equal(
            ["Wahrscheinlich möglich", "Bitte prüfen", "Erhältst du automatisch", "Tipp fürs nächste Jahr"],
            links.Select(link => link.QuerySelector(".group-link-name")!.TextContent));
        Assert.Equal(["2 Einträge", "1 Eintrag", "1 Eintrag", "1 Eintrag"], links.Select(link => link.QuerySelector(".group-link-count")!.TextContent));
        Assert.Equal(Marks, links.Select(Mark));
    }

    [Fact]
    public void The_overview_names_only_groups_with_entries()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [new CardGroup(ResultGroup.NeedsCheck, [Card("c", ResultGroup.NeedsCheck), Card("d", ResultGroup.NeedsCheck), Card("f", ResultGroup.NeedsCheck)])],
            []));

        Assert.Equal(
            ["gruppe-pruefen|Bitte prüfen|3 Einträge"],
            view.FindAll(".group-link").Select(link =>
                $"{link.GetAttribute("data-target")}|{link.QuerySelector(".group-link-name")!.TextContent}|{link.QuerySelector(".group-link-count")!.TextContent}"));
    }

    /// <summary>
    /// Ergebniskarten zum Auf- und Zuklappen (Plan 002, Abschnitt 3): Der Titel ist ein Knopf, das einzige Element der
    /// Überschrift, mit aria-expanded und aria-controls; der Inhalt hat keine role="region". Zu Beginn sind alle Karten
    /// zugeklappt und zeigen Titel, Vermerke und Kurzfassung.
    /// </summary>
    [Fact]
    public void A_card_starts_closed_and_its_title_opens_and_closes_it()
    {
        var openCards = new HashSet<string>(StringComparer.Ordinal);
        var card = Card("a") with
        {
            ShowsDifference = true,
            Scopes = [Block(Scope.Person(1), Row(TaxKind.Income, new ResultCell([Be, Ch], Applicability.Likely, null, 500, null)))],
        };

        var view = RenderView(One(card), openCards: openCards);

        var article = view.Find("article.result-card");
        Assert.Equal("abzug-a", article.GetAttribute("aria-labelledby"));
        Assert.Equal(["h4", "result-notes", "result-glance", "result-card-body"], article.Children.Select(child => child.LocalName == "h4" ? "h4" : child.ClassName));
        AssertToggle(view, "abzug-a", expanded: false);
        var toggle = view.Find("#abzug-a > button");
        Assert.Equal("Titel a", toggle.TextContent);
        Assert.Equal(["#i-chevron"], Icons(toggle));
        Assert.Equal("true", toggle.QuerySelector(".result-card-chevron")!.GetAttribute("aria-hidden"));
        Assert.Empty(openCards);

        view.Find("#abzug-a > button").Click();

        AssertToggle(view, "abzug-a", expanded: true);
        Assert.Equal(["abzug-a"], openCards);

        view.Find("#abzug-a > button").Click();

        AssertToggle(view, "abzug-a", expanded: false);
        Assert.Empty(openCards);
    }

    /// <summary>
    /// Welche Karten offen sind, hält der Schritt der Auswertung: Was in der Menge steht, ist beim Rendern offen, alles
    /// andere zu. So bleiben offene Karten nach der Checkliste offen (Plan 002, Entscheidungsprotokoll vom 2026-12-20).
    /// </summary>
    [Fact]
    public void Cards_in_the_set_are_open_and_the_others_closed()
    {
        var view = RenderView(AllGroups(), openCards: new HashSet<string>(["abzug-b", "tipp-e"], StringComparer.Ordinal));

        Assert.Equal(
            ["abzug-a|false", "abzug-b|true", "abzug-c|false", "abzug-d|false", "tipp-e|true"],
            view.FindAll(".result-card-toggle").Select(toggle => $"{toggle.ParentElement!.Id}|{toggle.GetAttribute("aria-expanded")}"));
        Assert.Equal(["abzug-b-inhalt", "tipp-e-inhalt"], view.FindAll(".result-card-body:not([hidden])").Select(body => body.Id));
    }

    /// <summary>Eine Tippkarte klappt wie eine Ergebniskarte auf und zu, hat aber keine Kurzfassung (Plan 002, Abschnitt 3).</summary>
    [Fact]
    public void Tip_cards_open_like_result_cards_but_have_no_summary()
    {
        var openCards = new HashSet<string>(StringComparer.Ordinal);

        var view = RenderView(new TaxEvaluation(2026, [], [Tip("e")]), openCards: openCards);

        var card = view.Find("#gruppe-tipps ~ article.result-card");
        Assert.Equal("tipp-e", card.GetAttribute("aria-labelledby"));
        Assert.Empty(card.QuerySelectorAll(".result-glance"));
        AssertToggle(view, "tipp-e", expanded: false);
        Assert.Equal("Säule 3a", view.Find("#tipp-e > button").TextContent);

        view.Find("#tipp-e > button").Click();

        AssertToggle(view, "tipp-e", expanded: true);
        Assert.Equal(["tipp-e"], openCards);
        Assert.Equal(["Zahle früher ein."], view.FindAll("#tipp-e-inhalt > .tip-list li").Select(li => li.TextContent));
    }

    /// <summary>
    /// Kurzfassung einer zugeklappten Karte (Plan 002, Abschnitt 3; Entscheidungsprotokoll vom 2026-12-20): je Zeile die
    /// Spalten mit dem Symbol des Status und dem abziehbaren Betrag, ohne ihn «bis» und der Höchstbetrag, ohne Betrag der
    /// Status in Worten; «Nicht erfüllt» ohne Symbol und ohne Betrag. Vor der Zeile stehen Bezug und Steuerart wie auf der
    /// Karte. Screenreader hören den Status auch vor einem Betrag.
    /// </summary>
    [Fact]
    public void The_summary_shows_status_and_amount_of_every_column()
    {
        var card = Card("a") with
        {
            Scopes =
            [
                Block(
                    Scope.Person(1),
                    Row(
                        TaxKind.Income,
                        new ResultCell([Be], Applicability.Likely, 7258, 7258, null),
                        new ResultCell([Ch], Applicability.NeedsCheck, 1234.5m, 1000, null))),
                Block(
                    Scope.Child(1),
                    Row(TaxKind.Income, new ResultCell([Be, Ch], Applicability.Automatic, 3400, null, null)),
                    Row(TaxKind.Wealth, new ResultCell([Be], Applicability.NotApplicable, 1000, null, null))),
                Block(Scope.Child(2), Row(TaxKind.Income, new ResultCell([Be], Applicability.Likely, null, null, null))),
            ],
        };

        var view = RenderView(One(card));

        var rows = view.FindAll("article.result-card > .result-glance > p.result-glance-row");
        Assert.Equal([null, "Kind 1, Einkommen", "Kind 1, Vermögen", "Kind 2"], rows.Select(row => row.QuerySelector(".result-glance-label")?.TextContent));
        Assert.Equal(
            [
                "Kanton|#i-haekchen|: Wahrscheinlich möglich,|CHF 7'258 / Bund|#i-frage|: Bitte prüfen,|CHF 1'000",
                "Kanton und Bund|#i-blitz|: Automatisch,|bis CHF 3'400",
                "Kanton|:|Nicht erfüllt",
                "Kanton|#i-haekchen|:|Wahrscheinlich möglich",
            ],
            rows.Select(row => string.Join(" / ", row.QuerySelectorAll(".result-glance-cell").Select(Glance))));
        Assert.Equal(
            ["result-glance-cell", "result-glance-cell glance-check", "result-glance-cell glance-auto", "result-glance-cell glance-none", "result-glance-cell"],
            view.FindAll(".result-glance-cell").Select(cell => cell.ClassName));

        // Ohne Spalten gibt es keine Kurzfassung.
        Assert.Empty(RenderView(One(Card("b"))).FindAll(".result-glance"));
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

        Assert.Equal("Kurz erklärt.", view.Find("#abzug-a-inhalt > .result-summary").TextContent);
        var cells = view.FindAll(".result-cell");
        Assert.Equal(["Kanton|Wahrscheinlich möglich|Abziehbar=CHF 7'258|Berechnung=Ohne Pensionskasse: 20 Prozent", "Bund|Bitte prüfen|Abziehbar=CHF 1'000|Höchstbetrag=CHF 1'234.50"], cells.Select(Describe));
        Assert.Contains("result-cells-two", view.Find(".result-cells").ClassList);
        Assert.Contains("result-cell-likely", cells[0].ClassList);
        Assert.Contains("result-cell-needs-check", cells[1].ClassList);
        Assert.Equal(["#i-haekchen", "#i-frage"], cells.Select(cell => string.Join(",", Icons(cell.QuerySelector(".result-cell-top > .result-status")!))));
        Assert.Equal(["result-amount", "result-calculation", "result-amount", "result-amount"], view.FindAll(".result-cell dd").Select(dd => dd.ClassName));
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
        Assert.Equal(["#i-blitz", string.Empty], view.FindAll(".result-status").Select(status => string.Join(",", Icons(status))));
        Assert.Contains("result-cell-not-applicable", view.FindAll(".result-cell")[1].ClassList);
        Assert.All(view.FindAll(".result-cells"), cells => Assert.DoesNotContain("result-cells-two", cells.ClassList));
    }

    [Fact]
    public void Persons_are_named_only_when_there_are_two()
    {
        var card = Card("a") with { Scopes = [Block(Scope.Person(1), Row(TaxKind.Income, new ResultCell([Be], Applicability.Likely, null, null, null)))] };

        var one = RenderView(One(card));
        Assert.Empty(one.FindAll(".result-scope h5"));
        Assert.Empty(one.FindAll(".result-glance-label"));
        var two = RenderView(One(card), labelsPersons: true);
        Assert.Equal(["Person 1"], two.FindAll(".result-scope h5").Select(h5 => h5.TextContent));
        Assert.Equal(["Person 1"], two.FindAll(".result-glance-label").Select(span => span.TextContent));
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
            view.FindAll(".result-card").Select(card => string.Join("|", card.QuerySelectorAll("h4 + .result-notes li").Select(li => li.TextContent))));
        var demo = view.FindAll(".result-notes li")[^1];
        Assert.Equal(["result-note", "result-note-demo"], demo.ClassList);
        Assert.Equal(["#i-warnung"], Icons(demo));
        Assert.All(view.FindAll(".result-notes li:not(.result-note-demo)"), note => Assert.Empty(Icons(note)));
    }

    /// <summary>Spec 002, AK-1.2: Auch eine Tippkarte trägt «Nicht geprüft», wenn ihr Eintrag nicht verifiziert ist.</summary>
    [Fact]
    public void Tip_cards_say_not_checked_only_when_unverified()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [],
            [
                Tip("e"),
                new TipCard(Deduction("f", verified: false), Text("Einkauf"), [new TipView(Scope.Person(1), Text("Kaufe ein."))], []),
            ]));

        var cards = view.FindAll("#gruppe-tipps ~ .result-card");
        Assert.Equal(2, cards.Count);
        Assert.Empty(cards[0].QuerySelectorAll(".result-notes"));
        var note = Assert.Single(cards[1].QuerySelectorAll("h4 + .result-notes li"));
        Assert.Equal("Nicht geprüft", note.TextContent);
        Assert.Equal(["result-note", "result-note-demo"], note.ClassList);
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
        var evaluation = new TaxEvaluation(2026, [], [Tip("e") with { Sources = sources }]);

        var card = RenderView(evaluation).Find("#gruppe-tipps ~ .result-card");

        var details = card.QuerySelector("#tipp-e-inhalt > details.result-details")!;
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Quellen", details.QuerySelector("summary")!.TextContent);
        Assert.Equal(["#i-chevron"], Icons(details.QuerySelector("summary")!));
        Assert.Equal("Die Links öffnen die offiziellen Quellen in einem neuen Tab.", details.QuerySelector("p.statement-note")!.TextContent);
        var links = details.QuerySelectorAll(".source-list a");
        Assert.Equal(["Kreisschreiben 18a", "TaxInfo Säule 3a"], links.Select(link => link.TextContent));
        Assert.Equal(["https://example.org/ks18a", "https://example.org/taxinfo"], links.Select(link => link.GetAttribute("href")));
        Assert.All(links, link =>
        {
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
            Assert.Equal(["#i-extern"], Icons(link));
        });
        Assert.Equal(["Stand 2025", "Ziffer 3; Ziffer 5.1", "Fassung 2026", "Ziffer 1"], details.QuerySelectorAll(".source-meta").Select(span => span.TextContent));
    }

    [Fact]
    public void Tip_cards_without_sources_have_no_sources_area()
    {
        Assert.Empty(RenderView(new TaxEvaluation(2026, [], [Tip("e")])).FindAll("details"));
    }

    [Fact]
    public void Tips_name_the_person_when_there_are_two()
    {
        var evaluation = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(2), Text("Zahle früher ein."))], [])]);

        Assert.Equal(["Person 2: Zahle früher ein."], RenderView(evaluation, labelsPersons: true).FindAll(".tip-list li").Select(li => li.TextContent));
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

        Assert.Equal(["Prüfe den Beleg.", "Kanton: Frag die Gemeinde."], view.FindAll(".result-scope > ul.open-points > li").Select(li => li.TextContent));
        var answers = view.FindAll(".open-answer");
        Assert.Equal(2, answers.Count);
        Assert.StartsWith("Deine Antwort «Weiss nicht» auf: Hast du Schuldzinsen?", answers[0].TextContent.Trim(), StringComparison.Ordinal);
        Assert.StartsWith("Deine Antwort «Weiss nicht» auf: Person 2: Bist du erwerbstätig?", answers[1].TextContent.Trim(), StringComparison.Ordinal);
        var buttons = view.FindAll(".open-answer button");
        Assert.Equal(["Antwort ändern: Hast du Schuldzinsen?", "Antwort ändern: Person 2: Bist du erwerbstätig?"], buttons.Select(button => button.GetAttribute("aria-label")));
        Assert.All(buttons, button => Assert.Equal("Ändern", button.TextContent));

        buttons[1].Click();
        view.FindAll(".open-answer button")[0].Click();

        // «Ändern» öffnet den Schritt der Frage (Plan 002, Entscheidungsprotokoll vom 2026-12-21).
        Assert.Equal(["erwerb@person:2#erwerb", "uebriges@household#schuldzinsen"], keys);
    }

    /// <summary>
    /// Ein eingetragener Betrag ohne Ergebnis steht auch auf der zugeklappten Karte, mit Knöpfen zu den fehlenden Angaben
    /// (Task 6.4d): nicht im Inhalt, der dann verborgen ist.
    /// </summary>
    [Fact]
    public void An_entered_amount_without_a_result_is_named_on_the_collapsed_card_and_leads_to_the_missing_question()
    {
        var income = Question("reineinkommen-be", "household.net_income_be", "Reineinkommen beim Kanton vor Abzug der Spenden");
        var card = new VisibleCard(new FlowCard(new CatalogQuestionCard("einkommen", new CatalogText("Einkommen")), ScopeKind.Household, [income], []), Scope.Household, [income]);
        var home = Question("heimkosten", "person.nursing_home_costs", "Heimkosten 2026");
        var personCard = new VisibleCard(new FlowCard(new CatalogQuestionCard("gesundheit", new CatalogText("Gesundheit")), ScopeKind.Person, [home], []), Scope.Person(2), [home]);
        var cell = new ResultCell([Be], Applicability.Likely, null, null, null);
        var result = Card("a") with
        {
            Scopes =
            [
                Block(Scope.Household, Row(TaxKind.Income, cell)) with
                {
                    Pending = new PendingView(
                        [6500],
                        [
                            new OpenAnswerView(new OpenAnswer("household.net_income_be", Scope.Household), card, income),
                            new OpenAnswerView(new OpenAnswer("person.nursing_home_costs", Scope.Person(2)), personCard, home),
                        ]),
                },
            ],
        };
        var keys = new List<string>();

        var view = RenderView(One(result), labelsPersons: true, onChange: keys.Add);

        AssertToggle(view, "abzug-a", expanded: false);
        var note = view.Find("article.result-card > .pending-amount");
        Assert.Equal("Dein Betrag von CHF 6'500 ist gespeichert. Für die Berechnung fehlt noch:", note.QuerySelector("p")!.TextContent);
        Assert.Equal(["Reineinkommen beim Kanton ergänzen", "Person 2: Heimkosten ergänzen"], note.QuerySelectorAll("button").Select(button => button.TextContent));

        note.QuerySelectorAll("button")[1].Click();
        view.FindAll(".pending-amount button")[0].Click();
        Assert.Equal(["gesundheit@person:2#heimkosten", "einkommen@household#reineinkommen-be"], keys);
    }

    /// <summary>Fehlt nichts, sagt die Karte, dass TaxBear nicht mit den Beträgen rechnet; ohne solche Beträge steht nichts.</summary>
    [Fact]
    public void Amounts_TaxBear_does_not_use_are_named_with_the_person_and_without_buttons()
    {
        var row = Row(TaxKind.Income, new ResultCell([Be], Applicability.Likely, null, null, null));
        var result = Card("a") with { Scopes = [Block(Scope.Person(1), row), Block(Scope.Person(2), row) with { Pending = new PendingView([100, 200], []) }] };

        var note = Assert.Single(RenderView(One(result), labelsPersons: true).FindAll(".pending-amount"));

        Assert.Equal(
            "Person 2: Deine Beträge sind gespeichert. TaxBear rechnet in deinem Fall nicht damit; wie sich der Abzug berechnet, steht in der Karte.",
            Normalized(note));
        Assert.Empty(note.QuerySelectorAll("button, ul"));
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

        var details = view.Find("#abzug-a-inhalt > details.result-details");
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Bedingungen, Belege und Quellen", details.QuerySelector("summary")!.TextContent);
        Assert.Equal(["#i-chevron"], Icons(details.QuerySelector("summary")!));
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
            Assert.Equal(["#i-extern"], Icons(link));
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

        var items = RenderView(One(card)).FindAll("details.result-details > .checklist-items > li");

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

    private static TaxEvaluation AllGroups() => new(
        2026,
        [
            new CardGroup(ResultGroup.Likely, [Card("a"), Card("b")]),
            new CardGroup(ResultGroup.NeedsCheck, [Card("c", ResultGroup.NeedsCheck)]),
            new CardGroup(ResultGroup.Automatic, [Card("d", ResultGroup.Automatic)]),
        ],
        [Tip("e")]);

    private static TipCard Tip(string id) => new(Deduction(id), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], []);

    private static string[] Icons(IElement element) => [.. element.QuerySelectorAll("use").Select(use => use.GetAttribute("href") ?? string.Empty)];

    /// <summary>Das Zeichen der Gruppe in einem Titel oder Knopf als Text, z. B. «group-mark mark-check|#i-frage».</summary>
    private static string Mark(IElement element)
    {
        var mark = element.QuerySelector(".group-mark")!;
        return $"{mark.ClassName}|{string.Join(",", Icons(mark))}";
    }

    /// <summary>Eine Spalte der Kurzfassung als Text, z. B. «Kanton|#i-haekchen|: Wahrscheinlich möglich,|CHF 7'258».</summary>
    private static string Glance(IElement cell) =>
        string.Join(
            "|",
            new[] { cell.QuerySelector(".result-glance-head")!.TextContent }
                .Concat(Icons(cell))
                .Concat(cell.QuerySelectorAll(".visually-hidden, .result-glance-value, .result-glance-status").Select(span => span.TextContent)));

    /// <summary>Knopf im Titel und Inhalt einer Karte: aufgeklappt oder zugeklappt, die Kurzfassung umgekehrt.</summary>
    private static void AssertToggle(IRenderedComponent<EvaluationView> view, string id, bool expanded)
    {
        var toggle = Assert.Single(view.Find($"h4#{id}").Children);
        Assert.Equal(["BUTTON", "button", "result-card-toggle"], [toggle.TagName, toggle.GetAttribute("type"), toggle.ClassName]);
        Assert.Equal(expanded ? "true" : "false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal($"{id}-inhalt", toggle.GetAttribute("aria-controls"));
        var body = view.Find($"#{id}-inhalt");
        Assert.Equal(["result-card-body", null], [body.ClassName, body.GetAttribute("role")]);
        Assert.Equal(!expanded, body.HasAttribute("hidden"));
        if (body.ParentElement!.Children.FirstOrDefault(child => child.ClassList.Contains("result-glance")) is { } glance)
        {
            Assert.Equal(expanded, glance.HasAttribute("hidden"));
        }
    }

    private IRenderedComponent<EvaluationView> RenderView(
        TaxEvaluation evaluation,
        bool labelsPersons = false,
        bool focusHeading = false,
        Action<string>? onChange = null,
        bool focusChecklistButton = false,
        Action? onChecklist = null,
        ISet<string>? openCards = null) =>
        Render<EvaluationView>(parameters => parameters
            .Add(view => view.Evaluation, evaluation)
            .Add(view => view.LabelsPersons, labelsPersons)
            .Add(view => view.FocusHeading, focusHeading)
            .Add(view => view.OnChange, onChange ?? (_ => { }))
            .Add(view => view.FocusChecklistButton, focusChecklistButton)
            .Add(view => view.OnChecklist, onChecklist ?? (() => { }))
            .Add(view => view.OpenCards, openCards ?? new HashSet<string>(StringComparer.Ordinal)));
}
