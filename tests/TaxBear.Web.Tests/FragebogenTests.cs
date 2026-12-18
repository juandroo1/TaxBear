using System.Text.Json;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.State;
using TaxBear.Web.Tests.Questionnaire;

namespace TaxBear.Web.Tests;

/// <summary>
/// Fragebogen im Browser (Task 3.2) mit dem Katalog im Repository: Laden (AK-2.8), Steuerjahr, Karten mit Pflichtantworten,
/// Eingaben, Themenwahl, Ende (AK-2.7), Übersicht und Ändern (AK-2.5), Zustand im sessionStorage (AK-2.6).
/// </summary>
public sealed class FragebogenTests : QuestionnaireTestContext
{
    private const string Summary = "Bitte prüfe die markierten Angaben.";
    private const string Choose = "Bitte wähle eine Antwort.";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    private static TaxYearCatalog Year2027 => RepositoryCatalogs.Of(2027);

    [Fact]
    public void Prerendering_shows_only_the_loading_state_and_loads_nothing()
    {
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        Server.Serve(includesUnverified: true, Year2026);

        var page = Render<Fragebogen>();

        Assert.Contains(page.FindAll("p"), p => p.TextContent == Loading);
        Assert.Empty(page.FindAll("button"));
        Assert.Empty(page.FindAll("input"));
        Assert.Empty(JSInterop.Invocations);
        Assert.Empty(Storage.Calls);
        Assert.Empty(Server.Requests);
    }

    /// <summary>
    /// AK-2.8: Der Client lädt den Index und die Kataloge aller angebotenen Steuerjahre, danach nichts mehr ausser nach dem
    /// ersten «Weiter» der Nachricht «started» für die Nutzungszahlen, die weder Antworten noch das Steuerjahr enthält
    /// (Task 5.3).
    /// </summary>
    [Fact]
    public void Client_loads_the_catalogs_of_all_offered_years_and_nothing_else()
    {
        Server.Serve(includesUnverified: true, Year2026, Year2027);
        Stored(null);

        var page = Open();
        Assert.Equal("/api/catalog", Server.Requests.First());
        Assert.Equal(["/api/catalog", "/api/catalog/2026", "/api/catalog/2027"], Server.Requests.Order(StringComparer.Ordinal));

        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        AnswerSteuerpflicht(page);
        Continue(page);
        page.Find("#q-zivilstand-household-married").Change(true);
        Assert.Equal(["/api/catalog", "/api/catalog/2026", "/api/catalog/2027", "/api/stats/event"], Server.Requests.Order(StringComparer.Ordinal));
        Assert.Equal("/api/stats/event", Server.Requests.Last());
        Assert.Equal(["""{"event":"started"}"""], Server.UsagePosts.Select(post => post.Body));
    }

    [Fact]
    public void Without_an_offered_tax_year_the_page_says_so()
    {
        Server.Serve(includesUnverified: false);
        Stored(null);

        var page = Open();

        Assert.Contains(page.FindAll("p"), p => p.TextContent == "Zurzeit sind die Angaben für kein Steuerjahr geprüft. Der Fragebogen ist deshalb noch nicht verfügbar.");
        Assert.Empty(page.FindAll("form"));
        Assert.Equal(["/api/catalog"], Server.Requests);
    }

    [Fact]
    public void Failed_load_shows_an_error_and_loads_again_on_request()
    {
        Server.Serve(includesUnverified: true, Year2026).Fail("/api/catalog/2026");
        Stored(null);

        var page = Open();
        Assert.Equal("Die Fragen konnten nicht geladen werden. Prüfe die Verbindung und versuche es noch einmal.", page.Find("p[role=alert]").TextContent);

        Button(page, "Erneut versuchen").Click();

        page.WaitForAssertion(() => Assert.Equal("Steuerpflicht", Heading(page)));
        Assert.Equal(["/api/catalog", "/api/catalog/2026", "/api/catalog", "/api/catalog/2026"], Server.Requests);
    }

    /// <summary>
    /// Den Hinweis auf die Demo nennt die Kopfzeile des Layouts (Spec 002, AK-1.2; DemoModeTests); der Fragebogen zeigt keinen
    /// eigenen, auch im Demo-Modus nicht.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Questionnaire_has_no_notice_of_its_own(bool includesUnverified)
    {
        Server.Serve(includesUnverified, Year2026);
        Stored(null);

        var page = Open();

        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.Empty(page.FindAll(".notice-demo"));
        Assert.DoesNotContain("Demo:", page.Markup, StringComparison.Ordinal);
    }

    /// <summary>Mit einem Steuerjahr keine Karte zum Steuerjahr; die Kopfzeile nennt es trotzdem.</summary>
    [Fact]
    public void With_one_tax_year_the_questionnaire_starts_with_the_first_card()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);

        var page = Open();

        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.Equal("Steuerjahr 2026", page.Find(".tax-year").TextContent.Trim());
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent == "Steuerjahr ändern");
        Assert.StartsWith("Karte 1 von ", page.Find(".progress-text").TextContent, StringComparison.Ordinal);
        Assert.True(Button(page, "Zurück").HasAttribute("disabled"));
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent.Trim() == "Zur Auswertung");
    }

    /// <summary>AK-2.8: Mit mehreren Steuerjahren wählt die Person eines und kann es ändern; die Antworten bleiben.</summary>
    [Fact]
    public void With_two_tax_years_the_person_chooses_one_and_can_change_it()
    {
        Server.Serve(includesUnverified: true, Year2026, Year2027);
        Stored(null);
        var page = Open();

        Assert.Equal("Steuerjahr", Heading(page));
        Assert.Equal("Für welches Steuerjahr möchtest du die Abzüge sehen?", page.Find("legend").TextContent);
        Assert.Equal(
            ["Steuerjahr 2026 (Steuererklärung 2027) – Entwurf", "Steuerjahr 2027 (Steuererklärung 2028) – Entwurf"],
            page.FindAll(".card-step label").Select(label => label.TextContent));
        Assert.Empty(page.FindAll(".tax-year"));

        Continue(page);
        Assert.Equal([Summary, Choose], Errors(page));

        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.Equal("Steuerjahr 2026", page.Find(".tax-year span").TextContent);
        Assert.StartsWith("Karte 2 von ", page.Find(".progress-text").TextContent, StringComparison.Ordinal);
        page.Find("#q-wohnsitz-household-true").Change(true);

        Button(page, "Steuerjahr ändern").Click();
        Assert.Equal("Steuerjahr", Heading(page));
        Assert.True(page.Find("#steuerjahr-2026").HasAttribute("checked"));
        page.Find("#steuerjahr-2027").Change(true);
        Continue(page);
        Assert.Equal("Deine Auswertung", Heading(page));

        Button(page, "Zurück").Click();
        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.True(page.Find("#q-wohnsitz-household-true").HasAttribute("checked"));
    }

    /// <summary>Ja/Nein und Auswahl brauchen eine Antwort; die Hinweise stehen bei den Fragen, der Fokus auf der Übersicht.</summary>
    [Fact]
    public void Continue_without_required_answers_marks_the_questions()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        Continue(page);

        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.Equal([Summary, Choose, Choose, Choose], Errors(page));
        var summary = page.Find(".error-summary");
        Assert.Equal("alert", summary.GetAttribute("role"));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(summary);
        var wohnsitz = page.Find("#q-wohnsitz-household");
        Assert.Equal("q-wohnsitz-household-fehler", wohnsitz.GetAttribute("aria-describedby"));
        Assert.Equal("true", page.Find("#q-wohnsitz-household-true").GetAttribute("aria-invalid"));

        page.Find("#q-wohnsitz-household-true").Change(true);
        Assert.Equal([Summary, Choose, Choose], Errors(page));
    }

    /// <summary>AK-2.7: Passt TaxBear nicht, endet der Fragebogen mit Hinweis und Link; «Zurück» führt zur Karte.</summary>
    [Fact]
    public void Exit_shows_the_text_and_the_official_source_and_leads_back()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        page.Find("#q-wohnsitz-household-false").Change(true);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        page.Find("#q-quellensteuer-household-false").Change(true);

        Continue(page);

        var exit = Year2026.Exits.Single(candidate => candidate.Id == "kein-wohnsitz-bern");
        var source = Year2026.Sources.Single(candidate => candidate.Id == exit.Source.Source);
        Assert.Equal("Hier endet der Fragebogen", Heading(page));
        Assert.Contains(page.FindAll("p"), p => p.TextContent == exit.Text.De);
        var link = page.Find(".card-step a");
        Assert.Equal(source.Url, link.GetAttribute("href"));
        Assert.Equal(source.Title, link.TextContent);
        Assert.Equal($"Offizielle Information: {source.Title}", link.ParentElement!.TextContent);
        Assert.Empty(page.FindAll("progress"));
        Assert.Equal(QuestionnaireStep.ExitKey, State.Position);

        Button(page, "Zurück").Click();
        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.True(page.Find("#q-wohnsitz-household-false").HasAttribute("checked"));
    }

    /// <summary>
    /// Themenwahl: Die Themen stehen als Kästchen unter der Frage der Karte, Folgefragen erscheinen unter ihrem Thema;
    /// nicht angekreuzte Themen sind nach «Weiter» «Nein».
    /// </summary>
    [Fact]
    public void Topics_are_checkboxes_with_their_follow_ups_and_unchecked_means_no()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        driver.AnswerUntil(RepositoryCatalogs.CaseProfile(2026, "referenzfall"), position => position.StartsWith("themen@", StringComparison.Ordinal));

        Assert.Equal("Persönliche Themen", Heading(page));
        Assert.Equal("Was trifft 2026 zu?", page.Find(".topics > legend").TextContent);
        Assert.Empty(page.FindAll(".follow-ups .question"));
        var pillar = page.Find("#q-saeule-3a-person-1");
        Assert.Equal("checkbox", pillar.GetAttribute("type"));

        pillar.Change(true);
        Assert.NotEmpty(page.FindAll(".topic .follow-ups .question"));
        page.Find("#q-saeule-3a-person-1").Change(false);
        Assert.Empty(page.FindAll(".follow-ups .question"));

        Continue(page);
        var answers = JsonDocument.Parse(LastWrite()).RootElement.GetProperty("answers").GetProperty("persons")[0];
        Assert.False(answers.GetProperty("pillar_3a").GetBoolean());
        Assert.False(answers.GetProperty("further_education").GetBoolean());
    }

    /// <summary>Beträge sind freiwillig und in fester Schreibweise; falsche Eingaben meldet «Weiter»; «Weiss nicht» sperrt das Feld.</summary>
    [Fact]
    public void Amounts_are_optional_and_checked()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        driver.AnswerUntil(RepositoryCatalogs.CaseProfile(2026, "referenzfall"), position => position.StartsWith("erwerb@", StringComparison.Ordinal));
        driver.AnswerCard(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        var label = page.Find("label[for=q-nettolohn-person-1]");
        Assert.EndsWith("(Lohnausweis, Ziffer 11) (optional)", label.TextContent, StringComparison.Ordinal);
        Assert.Equal("CHF", page.Find("#q-nettolohn-person-1-einheit").TextContent);
        var input = page.Find("#q-nettolohn-person-1");
        Assert.Equal("off", input.GetAttribute("autocomplete"));
        var help = page.FindAll(".help-bubble").Select(FragebogenDesignTests.HelpText).ToList();
        Assert.Contains("Damit rechnet TaxBear die übrigen Berufskosten und den Zweiverdienerabzug.", help);
        Assert.DoesNotContain(help, text => text.StartsWith("Optional", StringComparison.Ordinal));

        input.Change("85 000,5");
        Assert.Equal("85'000.50", page.Find("#q-nettolohn-person-1").GetAttribute("value"));
        Assert.Equal(85000.5m, Value("person:1", "person.net_wage"));

        page.Find("#q-nettolohn-person-1").Change("12.345");
        Continue(page);
        Assert.Equal([Summary, "Bitte gib einen Betrag in Franken ein, z. B. 1250 oder 1'250.50."], Errors(page));
        Assert.Equal("12.345", page.Find("#q-nettolohn-person-1").GetAttribute("value"));
        Assert.Equal("true", page.Find("#q-nettolohn-person-1").GetAttribute("aria-invalid"));

        page.Find("#q-nettolohn-person-1").Change(string.Empty);
        page.Find("#q-nettolohn-person-1-unknown").Change(true);
        Assert.True(page.Find("#q-nettolohn-person-1").HasAttribute("disabled"));
        Continue(page);
        Assert.Empty(Errors(page));
        Assert.Equal(FieldValue.Unknown, ProfileEdits.Get(State.Answers, Scope.Person(1), AnswerModel.Find("person.net_wage")!, 2026));
    }

    /// <summary>Zahlen prüfen die Grenzen von Frage und Feld; der Hinweis nennt sie.</summary>
    [Fact]
    public void Numbers_outside_their_limits_are_reported()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        var referenzfall = RepositoryCatalogs.CaseProfile(2026, "referenzfall");
        driver.AnswerUntil(referenzfall, position => position.StartsWith("erwerb@", StringComparison.Ordinal));
        driver.AnswerCard(referenzfall);

        page.Find("#q-arbeitstage-person-1").Change("400");
        Continue(page);
        Assert.Equal([Summary, "Die Zahl muss zwischen 0 und 366 liegen."], Errors(page));

        page.Find("#q-arbeitstage-person-1").Change("2.5");
        Continue(page);
        Assert.Equal([Summary, "Bitte gib eine ganze Zahl ein."], Errors(page));

        page.Find("#q-arbeitstage-person-1").Change("220");
        Continue(page);
        Assert.Empty(Errors(page));
        Assert.Equal(220m, Value("person:1", "person.workdays"));
    }

    /// <summary>Die Zahl der Kinder ist eine Pflichtantwort, auch 0; je Kind folgen eigene Karten, die Zahl der Karten wächst.</summary>
    [Fact]
    public void Children_count_is_required_and_adds_cards()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        AnswerSteuerpflicht(page);
        Continue(page);
        page.Find("#q-zivilstand-household-single").Change(true);
        page.Find("#q-wohnsituation-household-alone").Change(true);
        page.Find("#q-unterstuetzte-household").Change("0");

        Continue(page);
        Assert.Equal([Summary, "Bitte gib eine Anzahl ein, auch 0."], Errors(page));

        page.Find("#q-kinder-household").Change("21");
        Continue(page);
        Assert.Equal([Summary, "Die Zahl muss zwischen 0 und 20 liegen."], Errors(page));

        var total = Total(page);
        page.Find("#q-kinder-household").Change("2");
        Assert.True(Total(page) > total);
        Continue(page);
        Assert.Empty(Errors(page));
        Assert.Equal(2, State.Answers.Children.Count);
    }

    /// <summary>
    /// Zwei Fragen setzen die Wohnsituation, mit und ohne Ehe. Eine gespeicherte Antwort, die die Frage nicht anbietet,
    /// ist neu zu wählen (Entscheidungsprotokoll vom 2026-12-14, Einzelheiten des Fragebogens).
    /// </summary>
    [Fact]
    public void A_stored_choice_the_question_does_not_offer_must_be_chosen_again()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        AnswerSteuerpflicht(page);
        Continue(page);
        page.Find("#q-zivilstand-household-single").Change(true);
        page.Find("#q-wohnsituation-household-alone").Change(true);
        page.Find("#q-kinder-household").Change("0");
        page.Find("#q-unterstuetzte-household").Change("0");

        page.Find("#q-zivilstand-household-married").Change(true);
        Assert.Empty(page.FindAll("#q-wohnsituation-ehepaar-household input[checked]"));
        Continue(page);

        Assert.Equal("Haushalt", Heading(page));
        Assert.Equal([Summary, Choose], Errors(page));
        Assert.Equal("q-wohnsituation-ehepaar-household-fehler", page.Find("#q-wohnsituation-ehepaar-household").GetAttribute("aria-describedby"));
    }

    /// <summary>Kinder tragen ihre Nummer im Titel der Karte; ein Jahr hat vier Ziffern und ist eine Pflichtantwort.</summary>
    [Fact]
    public void Child_cards_carry_the_number_and_need_a_year()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored("""{"version":1,"taxYear":2026,"position":"kind@child:2","visited":[],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","living_arrangement":"alone","persons":[{}],"children":[{},{}],"supported_persons":[]}}""");
        var page = Open();

        Assert.Equal("Kind 2: Angaben zum Kind", Heading(page));
        Continue(page);
        Assert.Contains("Bitte gib ein Jahr ein.", Errors(page));

        page.Find("#q-kind-jahrgang-child-2").Change("15");
        Continue(page);
        Assert.Contains("Bitte gib ein Jahr mit vier Ziffern ein.", Errors(page));

        page.Find("#q-kind-jahrgang-child-2").Change("2015");
        Assert.DoesNotContain("Bitte gib ein Jahr mit vier Ziffern ein.", Errors(page));
        Assert.Equal(2015m, Value("child:2", "child.birth_year"));
    }

    /// <summary>Personen tragen nur bei Ehepaaren eine Nummer; die Erwerbssituation braucht mindestens eine Antwort.</summary>
    [Fact]
    public void Married_couples_get_a_card_per_person_and_employment_needs_an_answer()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        AnswerSteuerpflicht(page);
        Continue(page);
        page.Find("#q-zivilstand-household-married").Change(true);
        page.Find("#q-wohnsituation-ehepaar-household-with_spouse").Change(true);
        page.Find("#q-kinder-household").Change("0");
        page.Find("#q-unterstuetzte-household").Change("0");
        Continue(page);

        Assert.Equal("Person 1: Erwerb und Pensionskasse", Heading(page));
        Continue(page);
        Assert.Contains("Bitte wähle mindestens eine Antwort.", Errors(page));
    }

    /// <summary>
    /// AK-2.5: Im letzten Schritt steht oben die Auswertung, darunter alle Antworten; «Ändern» führt zur Karte, «Zur
    /// Auswertung» zurück (Entscheidungsprotokoll vom 2026-12-14, Task 4.1).
    /// </summary>
    [Fact]
    public void Overview_lists_the_answers_and_leads_to_the_cards()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);

        driver.Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal(["Deine Auswertung", "Deine Antworten"], page.FindAll(".result-step h2").Select(heading => heading.TextContent.Trim()));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find("#evaluation-title"));
        Assert.Empty(page.FindAll("progress"));
        var steuerpflicht = page.FindAll(".overview-card").First();
        Assert.Equal("Steuerpflicht", steuerpflicht.QuerySelector("h3")!.TextContent);
        Assert.Equal(
            ["Wohnst du bzw. wohnt ihr Ende 2026 im Kanton Bern?", "Ja"],
            steuerpflicht.QuerySelectorAll("dt, dd").Take(2).Select(element => element.TextContent));
        Assert.DoesNotContain(page.FindAll("p"), p => p.TextContent.Contains("Entwicklungsschritt", StringComparison.Ordinal));

        var change = page.FindAll(".overview-card button").Single(button => button.GetAttribute("aria-label") == "Ändern: Arbeitsweg");
        change.Click();
        Assert.Equal("Arbeitsweg", Heading(page));

        Button(page, "Zur Auswertung").Click();
        Assert.Equal("Deine Auswertung", Heading(page));

        Button(page, "Zurück").Click();
        Assert.Equal(driver.Walk.Cards[^1].Card.Card.Title.De, Heading(page));
    }

    /// <summary>AK-2.6: Jede Änderung landet im sessionStorage, im Format der Fallbeispiele.</summary>
    [Fact]
    public void Changes_are_mirrored_in_the_session_storage()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        page.Find("#q-wohnsitz-household-true").Change(true);

        Assert.Equal(
            """{"version":1,"taxYear":2026,"position":"steuerpflicht@household","visited":[],"answers":{"resident_in_bern":true,"persons":[{}]}}""",
            LastWrite());

        page.Find("#q-ganzes-jahr-household-true").Change(true);
        page.Find("#q-quellensteuer-household-false").Change(true);
        Continue(page);
        Assert.Equal(
            """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"reported":["started"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"persons":[{}]}}""",
            LastWrite());
    }

    /// <summary>AK-2.6: Nach einem Reload geht es an der gespeicherten Stelle mit den Antworten weiter.</summary>
    [Fact]
    public void Stored_state_is_restored_after_a_reload()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored("""{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","persons":[{}]}}""");

        var page = Open();

        Assert.Equal("Haushalt", Heading(page));
        Assert.True(page.Find("#q-zivilstand-household-single").HasAttribute("checked"));
        Assert.False(Button(page, "Zurück").HasAttribute("disabled"));
        Button(page, "Zurück").Click();
        Assert.True(page.Find("#q-wohnsitz-household-true").HasAttribute("checked"));
    }

    /// <summary>Ein beschädigter Eintrag oder eine andere Version heisst Neustart.</summary>
    [Theory]
    [InlineData("{kaputt")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{"version":2,"taxYear":2026,"answers":{}}""")]
    [InlineData("""{"taxYear":2026,"answers":{}}""")]
    [InlineData("""{"version":1,"taxYear":"2026","answers":{}}""")]
    [InlineData("""{"version":1,"position":4,"answers":{}}""")]
    [InlineData("""{"version":1,"visited":[1],"answers":{}}""")]
    [InlineData("""{"version":1,"answers":{"resident_in_bern":"ja"}}""")]
    [InlineData("""{"version":1,"answers":{"erfunden":true}}""")]
    [InlineData("""{"version":1}""")]
    public void Damaged_stored_state_starts_again(string stored)
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(stored);

        var page = Open();

        Assert.Equal("Steuerpflicht", Heading(page));
        Assert.Empty(page.FindAll("input[checked]"));
    }

    /// <summary>Gibt es die gespeicherte Karte nicht mehr, geht es bei der ersten Karte weiter, die nicht abgeschlossen ist.</summary>
    [Fact]
    public void Unknown_stored_position_continues_at_the_first_open_card()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored("""{"version":1,"taxYear":2026,"position":"kind@child:3","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"persons":[{}]}}""");

        var page = Open();

        Assert.Equal("Haushalt", Heading(page));
    }

    private static void AnswerSteuerpflicht(IRenderedComponent<Fragebogen> page)
    {
        page.Find("#q-wohnsitz-household-true").Change(true);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        page.Find("#q-quellensteuer-household-false").Change(true);
    }

    private static int Total(IRenderedComponent<Fragebogen> page) =>
        int.Parse(page.Find("progress").GetAttribute("max")!, System.Globalization.CultureInfo.InvariantCulture);

    private decimal Value(string scope, string path) =>
        ProfileEdits.Get(State.Answers, Scope.Parse(scope), AnswerModel.Find(path)!, 2026).AsNumber();
}
