using Bunit;

using TaxBear.Domain.Catalog;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Ein Schritt je Frage im Browser (Spec 002, AK-4.2, AK-4.3 und AK-4.6; Plan 002, Abschnitt 8): Die Frage ist die
/// Überschrift des Schritts und bekommt nach «Weiter» und «Zurück» den Fokus; darüber stehen der Titel der Karte mit
/// «Frage n von m» und der Balken für den ganzen Fragebogen. Stände von vor US-4 öffnen die erste Frage ohne Antwort.
/// </summary>
public sealed class QuestionStepTests : QuestionnaireTestContext
{
    private const string OldHousehold = """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","persons":[{}]}}""";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    private static TaxYearCatalog Year2027 => RepositoryCatalogs.Of(2027);

    [Fact]
    public void Continue_and_back_focus_the_question_of_the_new_step()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        page.Find("#q-wohnsitz-household-true").Change(true);
        Continue(page);

        var question = page.Find("#q-ganzes-jahr-household-frage");
        Assert.Equal("H2", question.TagName);
        Assert.Equal("Bist du bzw. seid ihr während des ganzen Jahres 2026 steuerpflichtig?", question.TextContent.Trim());
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(question);

        Button(page, "Zurück").Click();

        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find("#q-wohnsitz-household-frage"));
        Assert.True(page.Find("#q-wohnsitz-household-true").HasAttribute("checked"));
    }

    /// <summary>In der Themenwahl ist die Frage über allen Themen die Überschrift; sie bekommt den Fokus.</summary>
    [Fact]
    public void The_question_of_the_topic_choice_gets_the_focus()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(null);
        var page = Open();

        new QuestionnaireDriver(page, State, Year2026).AnswerUntil(
            RepositoryCatalogs.CaseProfile(2026, "referenzfall"),
            position => position == "themen@person:1#themenwahl");

        var heading = page.Find("#themenwahl-themen-person-1");
        Assert.Equal("H2", heading.TagName);
        Assert.Equal("Was trifft 2026 zu?", heading.TextContent.Trim());
        Assert.Equal("Persönliche Themen, Frage 1 von 2", Position(page));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(heading);
    }

    /// <summary>
    /// Über der Frage stehen der Titel der Karte mit «Frage n von m» als Text, keine Überschrift, und der Balken für den
    /// ganzen Fragebogen (AK-4.3). Antworten, die Fragen dazubringen, ändern beide Zahlen.
    /// </summary>
    [Fact]
    public void Progress_names_the_card_and_the_bar_counts_all_steps()
    {
        Server.Serve(includesUnverified: true, Year2026, Year2027);
        Stored(null);
        var page = Open();

        Assert.Equal("Steuerjahr", Position(page));
        var bar = page.Find("progress");
        Assert.Equal("Fortschritt im Fragebogen", bar.GetAttribute("aria-label"));
        Assert.Equal("1", bar.GetAttribute("value"));

        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        new QuestionnaireDriver(page, State, Year2026).AnswerUntil(
            RepositoryCatalogs.CaseProfile(2026, "referenzfall"),
            position => position == "erwerb@person:1#erwerb");

        Assert.Equal("Erwerb und Pensionskasse, Frage 1 von 3", Position(page));
        Assert.Equal("P", page.Find(".step-position").TagName);
        Assert.Single(page.FindAll(".question-step h2"));
        Assert.Equal("9", page.Find("progress").GetAttribute("value"));
        var before = Total(page);

        page.Find("#q-erwerb-person-1-employed_main").Change(true);

        Assert.Equal("Erwerb und Pensionskasse, Frage 1 von 8", Position(page));
        Assert.Equal("9", page.Find("progress").GetAttribute("value"));
        Assert.True(Total(page) > before + 4, $"Schritte vorher {before}, nachher {Total(page)}.");
        Assert.DoesNotContain("Karte", page.Find(".step-progress").TextContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ein Stand von vor US-4 im sessionStorage oder im localStorage: Die Person war auf der Karte «Haushalt» und hatte den
    /// Zivilstand beantwortet. Der Fragebogen öffnet die Wohnsituation; der Zivilstand bleibt (AK-4.6).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_old_position_opens_the_first_question_of_its_card_without_an_answer(bool inTab)
    {
        Server.Serve(includesUnverified: true, Year2026);
        if (inTab)
        {
            Stored(OldHousehold);
        }
        else
        {
            StoredOnDevice(OldHousehold);
        }

        var page = Open();

        Assert.Equal("Haushalt, Frage 2 von 4", Position(page));
        Assert.Equal("Wie wohnst du Ende 2026?", Heading(page));
        Assert.Equal("haushalt@household#wohnsituation", State.Position);

        Button(page, "Zurück").Click();

        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));
        Assert.True(page.Find("#q-zivilstand-household-single").HasAttribute("checked"));
    }

    private static int Total(IRenderedComponent<TaxBear.Web.Client.Pages.Fragebogen> page) =>
        int.Parse(page.Find("progress").GetAttribute("max")!, System.Globalization.CultureInfo.InvariantCulture);
}
