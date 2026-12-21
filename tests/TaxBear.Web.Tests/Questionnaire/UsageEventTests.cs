using System.Net;

using Bunit;

using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Nachrichten für die Nutzungszahlen aus dem Fragebogen (Task 5.3, AK-8.3; Entscheidungsprotokoll vom 2026-12-15):
/// «started» nach dem ersten erfolgreichen «Weiter», «completed» beim ersten Erreichen der Auswertung oder des Endes, je
/// Fragebogen höchstens einmal, ohne Cookie und ohne Antworten. Der Zustand merkt sich vor dem Versand, was geschickt ist;
/// nach «Daten löschen» zählt der nächste Fragebogen neu.
/// </summary>
public sealed class UsageEventTests : QuestionnaireTestContext
{
    private const string Started = """{"event":"started"}""";
    private const string Completed = """{"event":"completed"}""";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    private static TaxYearCatalog Year2027 => RepositoryCatalogs.Of(2027);

    [Fact]
    public void Started_follows_the_first_successful_continue_without_cookie_or_answers()
    {
        Server.Serve(includesUnverified: true, Year2026, Year2027);
        Stored(null);
        var page = Open();

        // Ohne Steuerjahr bleibt der Schritt stehen; die Wahl allein schickt nichts.
        Continue(page);
        Assert.NotEmpty(Errors(page));
        page.Find("#steuerjahr-2026").Change(true);
        Assert.Empty(Server.UsagePosts);

        Continue(page);

        var post = Assert.Single(Server.UsagePosts);
        Assert.Equal(Started, post.Body);
        Assert.Equal("application/json; charset=utf-8", post.ContentType);
        Assert.Equal("omit", post.Credentials);
        Assert.Equal(["started"], State.Reported);
        Assert.Contains("\"reported\":[\"started\"]", LastWrite(), StringComparison.Ordinal);
    }

    /// <summary>Der Zustand steht schon im sessionStorage, wenn die Nachricht weggeht: Ein Reload danach zählt nicht neu.</summary>
    [Fact]
    public void The_state_is_saved_before_the_message_goes_out()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var seen = new List<string>();
        Server.OnUsagePost = () => seen.Add(Storage.Tab[Key]);

        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal(2, seen.Count);
        Assert.Contains("\"reported\":[\"started\"]", seen[0], StringComparison.Ordinal);
        Assert.Contains("\"reported\":[\"completed\",\"started\"]", seen[1], StringComparison.Ordinal);
    }

    /// <summary>Weitere Schritte, «Zurück» und «Steuerjahr ändern» zählen nicht noch einmal.</summary>
    [Fact]
    public void Started_is_sent_once_per_questionnaire()
    {
        Server.Serve(includesUnverified: true, Year2026, Year2027);
        Stored(null);
        var page = Open();
        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        page.Find("#q-wohnsitz-household-true").Change(true);
        Continue(page);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        Continue(page);
        page.Find("#q-quellensteuer-household-false").Change(true);
        Continue(page);
        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));

        Button(page, "Zurück").Click();
        Continue(page);
        Button(page, "Steuerjahr ändern").Click();
        Continue(page);

        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.Equal([Started], Server.UsagePosts.Select(post => post.Body));
    }

    [Fact]
    public void Completed_follows_the_first_arrival_at_the_evaluation()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal([Started, Completed], Server.UsagePosts.Select(post => post.Body));
        Assert.All(Server.UsagePosts, post => Assert.Equal("omit", post.Credentials));

        Button(page, "Zurück").Click();
        Button(page, "Zur Auswertung").Click();
        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal(2, Server.UsagePosts.Count);
    }

    /// <summary>Auch das Ende zählt als abgeschlossen; erreicht die Person es noch einmal, zählt es nicht neu.</summary>
    [Fact]
    public void Completed_follows_the_first_arrival_at_the_exit()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        page.Find("#q-wohnsitz-household-false").Change(true);
        Continue(page);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        Continue(page);
        page.Find("#q-quellensteuer-household-false").Change(true);

        Continue(page);

        Assert.Equal("Hier endet der Fragebogen", Heading(page));
        Assert.Equal([Started, Completed], Server.UsagePosts.Select(post => post.Body));

        Button(page, "Zurück").Click();
        Continue(page);
        Assert.Equal("Hier endet der Fragebogen", Heading(page));
        Assert.Equal(2, Server.UsagePosts.Count);
    }

    /// <summary>Nach einem Reload geht es mit dem gespeicherten Stand weiter; was geschickt ist, geht nicht noch einmal weg.</summary>
    [Fact]
    public void A_reload_does_not_count_again()
    {
        var profile = RepositoryCatalogs.CaseProfile(2026, "referenzfall");
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, Year2026);
        driver.AnswerUntil(profile, position => !position.StartsWith("steuerpflicht@", StringComparison.Ordinal));
        Assert.Equal([Started], Server.UsagePosts.Select(post => post.Body));

        using var reload = new Reload(LastWrite(), Year2026);
        Assert.Equal("Haushalt, Frage 1 von 4", Position(reload.Page));
        new QuestionnaireDriver(reload.Page, reload.Questionnaire, Year2026).Complete(profile);

        Assert.Equal("Deine Auswertung", Heading(reload.Page));
        Assert.Equal([Completed], reload.Server.UsagePosts.Select(post => post.Body));
        Assert.Equal(["completed", "started"], reload.Questionnaire.Reported.Order(StringComparer.Ordinal));
    }

    /// <summary>Ein Reload in der Auswertung, «Zurück» und wieder «Zur Auswertung»: nichts Neues.</summary>
    [Fact]
    public void A_reload_at_the_evaluation_sends_nothing()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        using var reload = new Reload(LastWrite(), Year2026);

        Assert.Equal("Deine Auswertung", Heading(reload.Page));
        Button(reload.Page, "Zurück").Click();
        Button(reload.Page, "Zur Auswertung").Click();
        Assert.Equal("Deine Auswertung", Heading(reload.Page));
        Assert.Empty(reload.Server.UsagePosts);
        Assert.Equal(["/api/catalog", "/api/catalog/2026"], reload.Server.Requests);
    }

    [Fact]
    public void After_delete_data_the_next_questionnaire_counts_again()
    {
        var profile = RepositoryCatalogs.CaseProfile(2026, "referenzfall");
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();
        new QuestionnaireDriver(page, State, Year2026).Complete(profile);

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();

        Assert.Empty(State.Reported);
        Assert.Equal(2, Server.UsagePosts.Count);
        new QuestionnaireDriver(page, State, Year2026).Complete(profile);
        Assert.Equal([Started, Completed, Started, Completed], Server.UsagePosts.Select(post => post.Body));
    }

    /// <summary>Scheitert eine Nachricht, läuft der Fragebogen weiter: kein zweiter Versuch und keine Meldung.</summary>
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(null)]
    public void A_failed_message_is_not_repeated_and_shows_nothing(HttpStatusCode? status)
    {
        Server.UsageStatus = status;
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        new QuestionnaireDriver(page, State, Year2026).Complete(RepositoryCatalogs.CaseProfile(2026, "referenzfall"));

        Assert.Equal("Deine Auswertung", Heading(page));
        Assert.Equal([Started, Completed], Server.UsagePosts.Select(post => post.Body));
        Assert.Empty(page.FindAll("[role=alert], .error-summary, .field-error"));
        Assert.All(page.FindAll("[role=status]"), region => Assert.Equal(string.Empty, region.TextContent.Trim()));
        Assert.Equal(["completed", "started"], State.Reported.Order(StringComparer.Ordinal));
    }

    /// <summary>Ein neuer Tab nach einem Reload: eine neue Laufzeit des Clients mit dem gespeicherten Eintrag.</summary>
    private sealed class Reload : QuestionnaireTestContext
    {
        public Reload(string stored, params TaxYearCatalog[] catalogs)
        {
            Server.Serve(includesUnverified: true, catalogs);
            Stored(stored);
            Page = Open();
        }

        public IRenderedComponent<Fragebogen> Page { get; }

        public QuestionnaireState Questionnaire => State;
    }
}
