using AngleSharp.Dom;

using Bunit;

using TaxBear.Domain.Catalog;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.State;
using TaxBear.Web.Tests.Questionnaire;

namespace TaxBear.Web.Tests;

/// <summary>
/// Bereich «Deine Daten» unter dem Fragebogen (Task 3.3, AK-2.6): den Fortschritt mit Zustimmung im localStorage
/// speichern, «Daten löschen» für beide Speicher mit Rückfrage, und ein Browser, der keinen Speicher erlaubt.
/// </summary>
public sealed class DataControlsTests : QuestionnaireTestContext
{
    private const string Haushalt = """{"version":1,"taxYear":2026,"position":"haushalt@household#zivilstand","visited":["steuerpflicht@household#wohnsitz","steuerpflicht@household#ganzes-jahr","steuerpflicht@household#quellensteuer"],"answers":{"resident_in_bern":true,"full_year_liability":true,"withholding_tax":false,"marital_status":"single","persons":[{}]}}""";
    private const string Steuerpflicht = """{"version":1,"taxYear":2026,"position":"steuerpflicht@household#wohnsitz","visited":[],"answers":{"resident_in_bern":true,"persons":[{}]}}""";
    private const string Deleted = "Deine Antworten sind gelöscht.";
    private const string Unavailable = "Dein Browser lässt TaxBear keine Daten speichern. Deine Antworten gehen verloren, wenn du die Seite neu lädst oder schliesst.";

    private static TaxYearCatalog Year2026 => RepositoryCatalogs.Of(2026);

    [Fact]
    public void Saving_on_the_device_is_off_until_the_person_ticks_the_box()
    {
        Server.Serve(includesUnverified: true, Year2026);
        var page = Open();

        Assert.Equal("Deine Daten", page.Find("section.data-controls h2").TextContent);
        Assert.Equal("Fortschritt auf diesem Gerät speichern", page.Find("label[for=fortschritt-speichern]").TextContent);
        Assert.False(SaveBox(page).HasAttribute("checked"));
        Assert.Equal("fortschritt-speichern-hinweis", SaveBox(page).GetAttribute("aria-describedby"));
        Assert.Equal(
            "Ohne Häkchen bleiben deine Antworten nur in diesem Tab und verschwinden, wenn du ihn schliesst. Mit Häkchen bleiben sie in diesem Browser gespeichert, bis du sie löschst. Auf einem Gerät, das andere mitbenutzen, besser nicht ankreuzen.",
            page.Find("#fortschritt-speichern-hinweis").TextContent);

        page.Find("#q-wohnsitz-household-true").Change(true);
        Assert.True(Storage.Tab.ContainsKey(Key));
        Assert.DoesNotContain(Storage.Calls, call => call.Identifier == "localStorage.setItem");

        SaveBox(page).Change(true);
        Assert.True(SaveBox(page).HasAttribute("checked"));
        Assert.Equal(Storage.Tab[Key], Storage.Device[Key]);

        Continue(page);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        Assert.Contains("\"full_year_liability\":true", Storage.Device[Key], StringComparison.Ordinal);
        Assert.Equal(Storage.Tab[Key], Storage.Device[Key]);

        SaveBox(page).Change(false);
        Assert.False(SaveBox(page).HasAttribute("checked"));
        Assert.Empty(Storage.Device);

        Continue(page);
        page.Find("#q-quellensteuer-household-false").Change(true);
        Assert.Empty(Storage.Device);
        Assert.Contains("\"withholding_tax\":false", Storage.Tab[Key], StringComparison.Ordinal);
    }

    /// <summary>Ein neuer Tab hat einen leeren sessionStorage: Es geht mit dem Stand auf dem Gerät weiter.</summary>
    [Fact]
    public void A_new_tab_continues_with_the_progress_saved_on_the_device()
    {
        Server.Serve(includesUnverified: true, Year2026);
        StoredOnDevice(Haushalt);

        var page = Open();

        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));
        Assert.True(page.Find("#q-zivilstand-household-single").HasAttribute("checked"));
        Assert.True(SaveBox(page).HasAttribute("checked"));
        Assert.Contains("\"marital_status\":\"single\"", Storage.Tab[Key], StringComparison.Ordinal);
    }

    /// <summary>Der sessionStorage des Tabs hat Vorrang; der Eintrag auf dem Gerät heisst trotzdem Zustimmung.</summary>
    [Fact]
    public void The_tab_storage_takes_precedence_over_the_device()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(Steuerpflicht);
        StoredOnDevice(Haushalt);

        var page = Open();

        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.True(page.Find("#q-wohnsitz-household-true").HasAttribute("checked"));
        Assert.True(SaveBox(page).HasAttribute("checked"));
        Continue(page);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        Assert.Equal(Storage.Tab[Key], Storage.Device[Key]);
    }

    /// <summary>Ein beschädigter Eintrag auf dem Gerät heisst Neustart mit Kreuz; der nächste Stand überschreibt ihn.</summary>
    [Theory]
    [InlineData("{kaputt")]
    [InlineData("""{"version":2,"taxYear":2026,"answers":{}}""")]
    public void Damaged_device_storage_starts_again_with_the_box_ticked(string stored)
    {
        Server.Serve(includesUnverified: true, Year2026);
        StoredOnDevice(stored);

        var page = Open();

        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.Empty(page.FindAll(".card-step input[checked]"));
        Assert.True(SaveBox(page).HasAttribute("checked"));
        page.Find("#q-wohnsitz-household-true").Change(true);
        Assert.Equal(Storage.Tab[Key], Storage.Device[Key]);
    }

    /// <summary>Hat ein anderer Tab den Eintrag gelöscht, schreibt ihn dieser Tab nicht neu, und das Kreuz fällt weg.</summary>
    [Fact]
    public void After_another_tab_removed_the_entry_this_tab_stops_saving_on_the_device()
    {
        Server.Serve(includesUnverified: true, Year2026);
        StoredOnDevice(Steuerpflicht);
        var page = Open();
        Assert.True(SaveBox(page).HasAttribute("checked"));

        Storage.Device.Clear();
        page.Find("#q-wohnsitz-household-false").Change(true);

        Assert.Empty(Storage.Device);
        Assert.False(SaveBox(page).HasAttribute("checked"));
        Assert.Contains("\"resident_in_bern\":false", Storage.Tab[Key], StringComparison.Ordinal);
    }

    /// <summary>«Daten löschen» fragt zuerst; «Abbrechen» lässt alles stehen und gibt den Fokus dem Knopf zurück.</summary>
    [Fact]
    public void Delete_data_asks_first_and_cancel_keeps_everything()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(Haushalt);
        StoredOnDevice(Haushalt);
        var page = Open();

        Button(page, "Daten löschen").Click();

        var question = page.Find(".delete-question");
        Assert.Equal("Alle deine Antworten löschen, in diesem Tab und auf diesem Gerät? Das lässt sich nicht rückgängig machen.", question.TextContent);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(question);
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent.Trim() == "Daten löschen");

        Button(page, "Abbrechen").Click();

        Assert.Empty(page.FindAll(".delete-question"));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(Button(page, "Daten löschen"));
        Assert.Equal(Haushalt, Storage.Tab[Key]);
        Assert.Equal(Haushalt, Storage.Device[Key]);
        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));
        Assert.True(page.Find("#q-zivilstand-household-single").HasAttribute("checked"));
        Assert.Equal(string.Empty, Status(page).TextContent);
    }

    /// <summary>
    /// «Ja, löschen» leert beide Speicher und den Arbeitsspeicher und beginnt beim ersten Schritt, auch wenn er schon offen
    /// war: Seine Frage bekommt den Fokus, die Meldung bestätigt das Löschen, bis die Person weitermacht.
    /// </summary>
    [Fact]
    public void Delete_data_clears_both_storages_and_starts_again()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Stored(Steuerpflicht);
        StoredOnDevice(Steuerpflicht);
        var page = Open();
        Assert.True(page.Find("#q-wohnsitz-household-true").HasAttribute("checked"));

        Button(page, "Daten löschen").Click();
        var calls = Storage.Calls.Count;
        Button(page, "Ja, löschen").Click();

        Assert.Equal(["sessionStorage.removeItem", "localStorage.removeItem"], Storage.Calls.Skip(calls).Select(call => call.Identifier));
        Assert.Empty(Storage.Tab);
        Assert.Empty(Storage.Device);
        Assert.Same(StoredQuestionnaire.EmptyAnswers, State.Answers);
        Assert.Empty(State.Visited);
        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.Empty(page.FindAll(".card-step input[checked]"));
        Assert.False(SaveBox(page).HasAttribute("checked"));
        Assert.Equal(Deleted, Status(page).TextContent);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find(".question-step h2"));

        page.Find("#q-wohnsitz-household-false").Change(true);
        Assert.Equal(string.Empty, Status(page).TextContent);
        Assert.Contains("\"resident_in_bern\":false", Storage.Tab[Key], StringComparison.Ordinal);
        Assert.Empty(Storage.Device);
    }

    /// <summary>Mit zwei Steuerjahren beginnt der Fragebogen nach dem Löschen wieder bei der Wahl des Steuerjahrs.</summary>
    [Fact]
    public void With_two_tax_years_delete_data_starts_again_with_the_choice_of_the_year()
    {
        Server.Serve(includesUnverified: true, Year2026, RepositoryCatalogs.Of(2027));
        Stored(Haushalt);
        var page = Open();
        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();

        Assert.Equal("Steuerjahr", Position(page));
        Assert.Empty(page.FindAll(".card-step input[checked]"));
        Assert.Null(State.TaxYear);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find(".question-step h2"));

        SaveBox(page).Change(true);
        Assert.Equal(string.Empty, Status(page).TextContent);
    }

    /// <summary>
    /// Laden die Kataloge nicht, gibt es «Daten löschen» ohne das Kästchen; die Meldung bekommt den Fokus. Lädt der
    /// Fragebogen danach, beginnt er ohne Antworten und ohne die Meldung.
    /// </summary>
    [Fact]
    public void Delete_data_is_offered_when_the_catalogs_do_not_load()
    {
        Server.Serve(includesUnverified: true, Year2026).Fail("/api/catalog/2026");
        Stored(Haushalt);
        StoredOnDevice(Haushalt);
        var page = Open();
        Assert.NotNull(page.Find("p[role=alert]"));
        Assert.Empty(page.FindAll("#fortschritt-speichern"));

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();

        Assert.Empty(Storage.Tab);
        Assert.Empty(Storage.Device);
        Assert.Equal(Deleted, Status(page).TextContent);
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find("[role=status] p"));

        Button(page, "Erneut versuchen").Click();
        page.WaitForAssertion(() => Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page)));
        Assert.Empty(page.FindAll(".card-step input[checked]"));
        Assert.Equal(string.Empty, Status(page).TextContent);
    }

    [Fact]
    public void Delete_data_is_offered_without_an_offered_tax_year()
    {
        Server.Serve(includesUnverified: false);
        StoredOnDevice(Haushalt);
        var page = Open();
        Assert.Empty(page.FindAll("#fortschritt-speichern"));

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();

        Assert.Empty(Storage.Device);
        Assert.Equal(Deleted, Status(page).TextContent);
    }

    /// <summary>Erlaubt der Browser keinen Speicher, läuft der Fragebogen im Arbeitsspeicher, mit Hinweis und ohne Kästchen.</summary>
    [Fact]
    public void Without_storage_the_questionnaire_runs_in_memory()
    {
        Server.Serve(includesUnverified: true, Year2026);
        Storage.Blocked = true;
        var page = Open();

        Assert.Contains(page.FindAll("p.notice"), p => p.TextContent == Unavailable);
        Assert.Empty(page.FindAll("#fortschritt-speichern"));
        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));

        page.Find("#q-wohnsitz-household-true").Change(true);
        Continue(page);
        page.Find("#q-ganzes-jahr-household-true").Change(true);
        Continue(page);
        page.Find("#q-quellensteuer-household-false").Change(true);
        Continue(page);

        Assert.Equal("Haushalt, Frage 1 von 4", Position(page));
        Assert.True(State.Answers.ResidentInBern.Value);
        Assert.Equal(["sessionStorage.getItem"], Storage.Calls.Select(call => call.Identifier));

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();
        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
        Assert.Equal(Deleted, Status(page).TextContent);
    }

    /// <summary>Fällt der Speicher während der Sitzung aus, geht es im Arbeitsspeicher weiter; das Kästchen verschwindet.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Storage_that_fails_later_switches_to_memory(bool whileTicking)
    {
        Server.Serve(includesUnverified: true, Year2026);
        var page = Open();
        Assert.DoesNotContain(page.FindAll("p.notice"), p => p.TextContent == Unavailable);

        Storage.Blocked = true;
        if (whileTicking)
        {
            SaveBox(page).Change(true);
        }
        else
        {
            page.Find("#q-wohnsitz-household-true").Change(true);
        }

        Assert.Contains(page.FindAll("p.notice"), p => p.TextContent == Unavailable);
        Assert.Empty(page.FindAll("#fortschritt-speichern"));
        Assert.False(State.SaveOnDevice);
        Assert.Equal("Steuerpflicht, Frage 1 von 3", Position(page));
    }

    private static IElement SaveBox(IRenderedComponent<Fragebogen> page) => page.Find("#fortschritt-speichern");

    /// <summary>Die Live-Region für die Meldung nach dem Löschen; ohne Meldung ist sie leer.</summary>
    private static IElement Status(IRenderedComponent<Fragebogen> page) => page.Find("[role=status]");
}
