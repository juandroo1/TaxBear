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
/// Die Checkliste zum Drucken (AK-4.1, AK-4.2; Entscheidungsprotokoll vom 2026-12-14, Task 4.2), an einer erfundenen
/// Auswertung: Kopf mit Steuerjahr und Hinweis, Gruppen, je Abzug Titel, Spalten ohne «Berechnung», Ort, Ziffer, Belege
/// zum Abhaken und Quellen mit Adresse; keine Antworten aus dem Fragebogen.
/// </summary>
public sealed class ChecklistViewTests : QuestionnaireTestContext
{
    private const string PrintHint = "Für ein PDF wählst du im Druckfenster deines Browsers statt eines Druckers das Speichern als PDF.";
    private const string NewTab = "Die Links öffnen die offiziellen Quellen in einem neuen Tab.";

    [Fact]
    public void Head_names_the_tax_year_and_that_TaxBear_is_no_tax_advice()
    {
        var view = RenderView(new TaxEvaluation(2026, [], []));

        Assert.Equal("Checkliste für deine Steuererklärung", view.Find("h2").TextContent);
        var paragraphs = view.FindAll("section.print-checklist > p");
        Assert.Equal(
            [
                "Steuerjahr 2026 (Steuererklärung 2027)",
                "TaxBear ist keine Steuerberatung. Die Checkliste zeigt, welche Abzüge nach deinen Antworten in Frage kommen. Ob und wie viel du abziehen kannst, entscheidet die Steuerverwaltung abschliessend.",
                "Kanton steht für die Kantons- und Gemeindesteuern des Kantons Bern, Bund für die direkte Bundessteuer.",
                "Die Checkliste nennt keine Antworten aus dem Fragebogen, nur Beträge. Bedingungen, Berechnungen und offene Punkte stehen in der Auswertung.",
                PrintHint,
                NewTab,
            ],
            paragraphs.Select(p => p.TextContent));

        // Wie im Entwurf mit dem Symbol Info vor dem Text des Hinweises und dem Drucker im Knopf (Spec 002, Task 2.7).
        Assert.Equal(["notice"], paragraphs[1].ClassList);
        AssertIcon(paragraphs[1], "info");

        // Gedruckt werden Titel, Steuerjahr und Hinweise, nicht die Knöpfe und die Hinweise zur Bedienung.
        Assert.Equal(
            [false, false, false, false, true, true],
            paragraphs.Select(p => p.ClassList.Contains("no-print")));
        var buttons = view.Find(".step-buttons");
        Assert.Contains("no-print", buttons.ClassList);
        Assert.Equal(["Drucken oder als PDF speichern", "Zurück zur Auswertung"], buttons.QuerySelectorAll("button").Select(button => button.TextContent));
        Assert.Equal("#i-drucker", buttons.QuerySelector("button.button-primary > svg.icon:first-child > use")?.GetAttribute("href"));
        Assert.Empty(buttons.QuerySelectorAll("button.button-secondary svg"));
        Assert.Empty(view.FindAll("h3"));
    }

    /// <summary>
    /// Spec 002, AK-1.2: Im Demo-Modus nennt die Checkliste den Hinweis selbst, damit er mitgedruckt wird. Er heisst wie im
    /// Entwurf <c>notice-box-demo</c>; <c>notice-demo</c> ist das Band in der Kopfzeile (Task 2.4).
    /// </summary>
    [Fact]
    public void In_demo_mode_the_printed_head_says_so()
    {
        var note = RenderView(new TaxEvaluation(2027, [], []), includesUnverified: true).Find("p.notice-box-demo");

        Assert.Equal("Demo: Diese Checkliste beruht auf Angaben, die noch nicht geprüft sind.", note.TextContent);
        Assert.Equal(["notice", "notice-box-demo"], note.ClassList);
        AssertIcon(note, "warnung");
        Assert.Empty(RenderView(new TaxEvaluation(2027, [], [])).FindAll("p.notice-box-demo"));
        Assert.Empty(RenderView(new TaxEvaluation(2027, [], []), includesUnverified: true).FindAll(".notice-demo"));
    }

    [Fact]
    public void Groups_come_in_order_and_open_points_are_left_to_the_evaluation()
    {
        var view = RenderView(new TaxEvaluation(
            2026,
            [
                new CardGroup(ResultGroup.Likely, [Card("a"), Card("b")]),
                new CardGroup(ResultGroup.NeedsCheck, [Card("c", ResultGroup.NeedsCheck)]),
                new CardGroup(ResultGroup.Automatic, [Card("d", ResultGroup.Automatic)]),
            ],
            [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(1), Text("Zahle früher ein."))], [])]));

        Assert.Equal(["Wahrscheinlich möglich", "Bitte prüfen", "Erhältst du automatisch", "Tipp fürs nächste Jahr"], view.FindAll("h3").Select(h3 => h3.TextContent));

        // Die Gruppen wie in der Auswertung, ihr Titel mit dem Zeichen der Gruppe vor dem Namen (Spec 002, Task 2.7).
        var groups = view.FindAll("section.print-checklist > section");
        Assert.All(groups, group => Assert.Equal(["result-group"], group.ClassList));
        Assert.Equal(
            ["group-mark #i-haekchen", "group-mark mark-check #i-frage", "group-mark mark-auto #i-blitz", "group-mark mark-tip #i-gluehbirne"],
            groups.Select(group => group.QuerySelector("h3 > span:first-child"))
                .Select(mark => mark is null ? "kein Zeichen" : $"{mark.ClassName} {mark.QuerySelector("svg.icon > use")?.GetAttribute("href")}"));
        Assert.All(groups, group => Assert.Equal(group.GetAttribute("aria-labelledby"), group.QuerySelector("h3")!.Id));
        Assert.Equal(["Titel a", "Titel b", "Titel c", "Titel d", "Säule 3a"], view.FindAll("h4").Select(h4 => h4.TextContent));
        Assert.Equal(
            "Nach deinen Antworten sind die Bedingungen erfüllt. Diese Abzüge machst du in der Steuererklärung selbst geltend, z. B. mit Beträgen und Belegen oder mit Angaben zu deinen Kindern.",
            view.Find("#checkliste-wahrscheinlich + p").TextContent);
        Assert.Equal("Bei diesen Abzügen ist nach deinen Antworten etwas offen. Was du prüfen solltest, steht in der Auswertung.", view.Find("#checkliste-pruefen + p").TextContent);
        Assert.Equal("Diese Abzüge gewährt die Steuerverwaltung laut Quelle von sich aus. Sie stehen hier zur Information.", view.Find("#checkliste-automatisch + p").TextContent);
        Assert.Equal("Diese Möglichkeiten wirken erst in einem späteren Steuerjahr.", view.Find("#checkliste-tipps + p").TextContent);
        Assert.Equal(["Zahle früher ein."], view.FindAll(".tip-list li").Select(li => li.TextContent));
    }

    /// <summary>
    /// AK-4.2: Spalten mit Status, «Abziehbar» und «Höchstbetrag», aber ohne Kurzbeschreibung, «Berechnung», offene Punkte,
    /// Fragen mit «Weiss nicht» und Bedingungen; sie können Antworten wiederholen, z. B. Arbeitstage und Kilometer.
    /// </summary>
    [Fact]
    public void A_card_shows_amounts_but_no_answers()
    {
        var question = Question("schuldzinsen", "household.debt_interest", "Hast du Schuldzinsen?");
        var visible = new VisibleCard(new FlowCard(new CatalogQuestionCard("uebriges", new CatalogText("Übriges")), ScopeKind.Household, [question], []), Scope.Household, [question]);
        var card = Card("a", ResultGroup.NeedsCheck) with
        {
            Summary = Text("Kurz erklärt."),
            Scopes =
            [
                Block(
                    Scope.Person(1),
                    Row(
                        TaxKind.Income,
                        new ResultCell([Be], Applicability.Likely, 7258, 7258, Text("220 Tage am Arbeitsort, je 14 km")),
                        new ResultCell([Ch], Applicability.NeedsCheck, 1234.5m, 1000, null))) with
                {
                    Messages = [new MessageView("pruefen", [], Text("Du arbeitest im Geschäft deines Ehegatten mit."))],
                    OpenAnswers = [new OpenAnswerView(new OpenAnswer("household.debt_interest", Scope.Household), visible, question)],
                },
            ],
            Conditions = [new StatementView(Text("Du bist angestellt."), StatementNote.None, [])],
        };

        var view = RenderView(One(card), labelsPersons: true);

        var cells = view.FindAll(".result-cell");
        Assert.Equal(["Kanton|Wahrscheinlich möglich|Abziehbar=CHF 7'258", "Bund|Bitte prüfen|Abziehbar=CHF 1'000|Höchstbetrag=CHF 1'234.50"], cells.Select(Describe));
        Assert.Contains("result-cells-two", view.Find(".result-cells").ClassList);
        Assert.Equal(["Person 1"], view.FindAll(".result-scope h5").Select(h5 => h5.TextContent));
        var text = Normalized(view.Find(".print-card"));
        Assert.All(
            ["Kurz erklärt.", "220 Tage", "Berechnung", "Du arbeitest im Geschäft", "Schuldzinsen", "Weiss nicht", "Du bist angestellt.", "Bedingungen, Belege und Quellen"],
            forbidden => Assert.DoesNotContain(forbidden, text, StringComparison.Ordinal));
        Assert.Empty(view.FindAll("details, button.link-button"));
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
                        Card("a"),
                        Card("b") with { ShowsDifference = true, OnlyJurisdiction = Be },
                        Card("c") with { ShowsDifference = true, OnlyJurisdiction = Ch, Deduction = Deduction("c", verified: false) },
                    ]),
            ],
            []));

        Assert.Equal(
            ["", "Nur Kanton|Kanton und Bund unterschiedlich", "Nur Bund|Kanton und Bund unterschiedlich|Nicht geprüft"],
            view.FindAll(".print-card").Select(card => string.Join("|", card.QuerySelectorAll(".result-notes li").Select(li => li.TextContent))));
        Assert.Equal(["result-note", "result-note-demo"], view.FindAll(".result-notes li")[^1].ClassList);
    }

    /// <summary>Spec 002, AK-1.2: Auch eine Tippkarte der Checkliste trägt «Nicht geprüft», wenn ihr Eintrag nicht verifiziert ist.</summary>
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

        var cards = view.FindAll("#checkliste-tipps ~ .print-card");
        Assert.Equal(2, cards.Count);
        Assert.Empty(cards[0].QuerySelectorAll(".result-notes"));
        var note = Assert.Single(cards[1].QuerySelectorAll("h4 + .result-notes li"));
        Assert.Equal("Nicht geprüft", note.TextContent);
        Assert.Equal(["result-note", "result-note-demo"], note.ClassList);
    }

    [Fact]
    public void Locations_item_documents_and_sources_are_listed_with_addresses()
    {
        var card = Card("a") with
        {
            Conditions = [new StatementView(Text("Höchstens 3 Jahre."), StatementNote.Only, [Be])],
            Documents =
            [
                new StatementView(Text("Lohnausweis."), StatementNote.Jurisdiction, [Ch]),
                new StatementView(Text("Kontoauszug."), StatementNote.OneSided, [Be]),
            ],
            Location = new LocationView(Text("Berufskosten > Fahrkosten"), Text("Formular 6, Ziffer 6.1"), 2025, true),
            Taxme = new TaxmeView(Text("Berufskosten"), Text("Menüpunkte «Fahrkosten ÖV, Fahrrad usw.»"), 2025, true),
            AssessmentItem = new CatalogAssessmentItem("6.1", "be-a", "S. 2"),
            Sources =
            [
                new SourceView(new CatalogSource("be-a", "Wegleitung 2025", "Steuerverwaltung", "Steuerjahr 2025", "https://example.org/wegleitung"), ["S. 10", "S. 20"]),
                new SourceView(new CatalogSource("ch-b", "DBG", "Bund", "Stand 2026", "https://example.org/dbg"), ["Art. 26"]),
            ],
        };

        var article = RenderView(One(card)).Find(".print-card");

        Assert.Equal(
            ["Ort in der Steuererklärung", "Ort in TaxMe-Online", "Ziffer in der Veranlagungsverfügung", "Belege", "Quellen"],
            article.QuerySelectorAll("h5").Select(h5 => h5.TextContent));
        var locations = article.QuerySelectorAll(".location");
        Assert.Equal(["Berufskosten > Fahrkosten", "Formular 6, Ziffer 6.1", "gemäss Wegleitung 2025"], locations[0].QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Equal(["Berufskosten", "Menüpunkte «Fahrkosten ÖV, Fahrrad usw.»", "gemäss TaxMe-Online 2025"], locations[1].QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Equal("6.1", article.QuerySelector(".location + h5 + p")!.TextContent);

        var documents = article.QuerySelectorAll(".document-checks li");
        Assert.Equal(["Bund: Lohnausweis.", "Kontoauszug. Steht nur in Quellen des Kantons."], documents.Select(Normalized));
        Assert.All(documents, document =>
        {
            var box = document.QuerySelector("label > input[type=checkbox]");
            Assert.NotNull(box);
            Assert.False(box.HasAttribute("checked"));
        });

        var links = article.QuerySelectorAll(".source-list a");
        Assert.Equal(["Wegleitung 2025", "DBG"], links.Select(link => link.TextContent));
        Assert.Equal(["https://example.org/wegleitung", "https://example.org/dbg"], links.Select(link => link.GetAttribute("href")));
        Assert.All(links, link =>
        {
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
        });
        Assert.Equal(["Steuerjahr 2025", "S. 10; S. 20", "Stand 2026", "Art. 26"], article.QuerySelectorAll(".source-meta").Select(span => span.TextContent));
        Assert.Equal(["https://example.org/wegleitung", "https://example.org/dbg"], article.QuerySelectorAll(".source-url").Select(span => span.TextContent));

        // Den neuen Tab nennt die Checkliste einmal oben, die Bedingungen gar nicht.
        Assert.DoesNotContain(article.QuerySelectorAll("p"), p => p.TextContent == NewTab);
        Assert.DoesNotContain("Höchstens 3 Jahre.", article.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Ticks_go_into_the_given_set_and_come_back_from_it()
    {
        var card = Card("a") with
        {
            Documents = [new StatementView(Text("Lohnausweis."), StatementNote.None, []), new StatementView(Text("Belege."), StatementNote.None, [])],
        };
        var ticked = new HashSet<string>(StringComparer.Ordinal);

        RenderView(One(card), ticked: ticked).FindAll(".document-checks input")[1].Change(true);

        Assert.Equal(["a/1"], ticked);
        var again = RenderView(One(card), ticked: ticked).FindAll(".document-checks input");
        Assert.Equal([false, true], again.Select(box => box.HasAttribute("checked")));

        again[1].Change(false);

        Assert.Empty(ticked);
    }

    [Fact]
    public void Business_items_list_their_documents_to_tick()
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
        var ticked = new HashSet<string>(StringComparer.Ordinal);

        var view = RenderView(One(card), ticked: ticked);

        var items = view.FindAll(".checklist-items > li");
        Assert.Equal(["Fahrzeug", "Nur Bund Steht nur in Quellen des Bundes."], items.Select(item => Normalized(item.QuerySelector(".checklist-title")!)));
        Assert.Equal("Belege", items[0].QuerySelector(".checklist-documents")!.TextContent);
        Assert.Equal(["Rechnungen."], items[0].QuerySelectorAll(".document-checks li").Select(Normalized));
        Assert.Empty(items[1].QuerySelectorAll(".document-checks"));
        Assert.DoesNotContain("Kosten des Geschäftsfahrzeugs.", view.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Mit Fahrtenkontrolle.", view.Markup, StringComparison.Ordinal);

        items[0].QuerySelector(".document-checks input")!.Change(true);

        Assert.Equal(["checkliste/fahrzeug/0"], ticked);
    }

    [Fact]
    public void Tips_name_the_person_and_list_their_sources_with_addresses()
    {
        var sources = new[] { new SourceView(new CatalogSource("ch-ks", "Kreisschreiben 18a", "ESTV", "Stand 2025", "https://example.org/ks18a"), ["Ziffer 3"]) };
        var evaluation = new TaxEvaluation(2026, [], [new TipCard(Deduction("e"), Text("Säule 3a"), [new TipView(Scope.Person(2), Text("Zahle früher ein."))], sources)]);

        var tip = RenderView(evaluation, labelsPersons: true).Find("#checkliste-tipps ~ .print-card");

        Assert.Equal(["Person 2: Zahle früher ein."], tip.QuerySelectorAll(".tip-list li").Select(li => li.TextContent));
        Assert.Equal(["Quellen"], tip.QuerySelectorAll("h5").Select(h5 => h5.TextContent));
        Assert.Equal(["https://example.org/ks18a"], tip.QuerySelectorAll(".source-url").Select(span => span.TextContent));
        Assert.Empty(tip.QuerySelectorAll("details"));
    }

    [Fact]
    public void Print_opens_the_print_dialog_of_the_browser()
    {
        JSInterop.SetupVoid("print");
        var view = RenderView(new TaxEvaluation(2026, [], []));

        view.FindAll("button").Single(button => button.TextContent == "Drucken oder als PDF speichern").Click();

        Assert.Single(JSInterop.VerifyInvoke("print").Arguments.DefaultIfEmpty());
    }

    [Fact]
    public void Back_leaves_the_checklist_and_the_title_gets_the_focus()
    {
        var back = 0;
        var view = RenderView(new TaxEvaluation(2026, [], []), onBack: () => back++);

        LastFocus().Arguments[0].ShouldBeElementReferenceTo(view.Find("h2"));

        view.FindAll("button").Single(button => button.TextContent == "Zurück zur Auswertung").Click();

        Assert.Equal(1, back);
    }

    /// <summary>Ein Hinweis wie im Entwurf: das Symbol am Anfang, danach der Text in einem eigenen span.</summary>
    private static void AssertIcon(IElement notice, string icon)
    {
        Assert.Equal(["svg", "span"], notice.Children.Select(child => child.LocalName));
        var svg = notice.Children[0];
        Assert.Equal(["icon", "true", $"#i-{icon}"], [svg.GetAttribute("class"), svg.GetAttribute("aria-hidden"), svg.QuerySelector("use")!.GetAttribute("href")]);
    }

    private IRenderedComponent<ChecklistView> RenderView(
        TaxEvaluation evaluation,
        bool labelsPersons = false,
        bool includesUnverified = false,
        ISet<string>? ticked = null,
        Action? onBack = null) =>
        Render<ChecklistView>(parameters => parameters
            .Add(view => view.Evaluation, evaluation)
            .Add(view => view.LabelsPersons, labelsPersons)
            .Add(view => view.IncludesUnverified, includesUnverified)
            .Add(view => view.Ticked, ticked ?? new HashSet<string>(StringComparer.Ordinal))
            .Add(view => view.OnBack, onBack ?? (() => { })));
}
