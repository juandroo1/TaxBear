using Bunit;

using TaxBear.Domain.Catalog;
using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Tests.Questionnaire;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>
/// Die Checkliste im Fragebogen (AK-4.1; Entscheidungsprotokoll vom 2026-12-14, Task 4.2): Sie ersetzt die Auswertung im
/// selben Schritt, ohne Request, mit dem Fokus auf ihrem Titel und zurück auf dem Knopf. Der Tab heisst während der
/// Checkliste nach ihr; die Haken bleiben, bis die Person die Auswertung verlässt, und landen in keinem Speicher.
/// </summary>
public sealed class ChecklistPageTests : QuestionnaireTestContext
{
    /// <summary>Der Stand nach dem Referenzfall; EvaluationPageTests hält die Datei aktuell.</summary>
    private const string StatePath = "tests/TaxBear.E2E/Data/referenzfall-2026.json";

    private const string ToChecklist = "Checkliste zum Drucken";
    private const string ChecklistTitle = "Checkliste für deine Steuererklärung";
    private const string ChecklistTab = "Checkliste Steuerjahr 2026 – TaxBear";
    private const string QuestionnaireTab = "Fragebogen – TaxBear";

    [Fact]
    public void The_checklist_replaces_the_evaluation_and_back_leads_to_the_button()
    {
        var page = OpenEvaluation(RepositoryCatalogs.Of(2026));
        var requests = Server.Requests.ToList();
        var stored = Storage.Tab[Key];
        var titles = page.FindAll("section.evaluation h4").Select(h4 => h4.TextContent).ToList();
        Assert.NotEmpty(titles);
        Assert.Empty(Document.Titles);

        // Offene Karten bleiben offen, wie die abgehakten Belege (Plan 002, Entscheidungsprotokoll vom 2026-12-20).
        var card = page.FindAll(".result-card-toggle")[^1].ParentElement!.Id!;
        page.Find($"#{card} > button").Click();
        Assert.Equal(["questionnaire", "questionnaire-result"], page.Find("h1").ParentElement!.ClassList);

        Button(page, ToChecklist).Click();

        // Die Checkliste hat ihre eigene Hülle (Plan 002, Task 2.7).
        Assert.Equal(["questionnaire", "questionnaire-checklist"], page.Find("h1").ParentElement!.ClassList);
        Assert.Equal(ChecklistTitle, Heading(page));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(page.Find("section.print-checklist h2"));
        Assert.Equal(titles, page.FindAll("section.print-checklist h4").Select(h4 => h4.TextContent));
        Assert.Equal(
            "Demo: Diese Checkliste beruht auf Angaben, die noch nicht geprüft sind.",
            page.Find("section.print-checklist p.notice-box-demo").TextContent);
        Assert.Empty(page.FindAll("section.evaluation"));
        Assert.DoesNotContain(page.FindAll("h2"), h2 => h2.TextContent == "Deine Antworten");
        Assert.Equal([ChecklistTab], Document.Titles);

        page.FindAll(".document-checks input")[0].Change(true);
        Button(page, "Zurück zur Auswertung").Click();

        Assert.Equal("Deine Auswertung", Heading(page));
        LastFocus().Arguments[0].ShouldBeElementReferenceTo(Button(page, ToChecklist));
        Assert.Equal([ChecklistTab, QuestionnaireTab], Document.Titles);
        Assert.Equal([card], page.FindAll(".result-card-toggle[aria-expanded='true']").Select(toggle => toggle.ParentElement!.Id));
        Assert.Equal(["questionnaire", "questionnaire-result"], page.Find("h1").ParentElement!.ClassList);

        Button(page, ToChecklist).Click();

        Assert.True(page.FindAll(".document-checks input")[0].HasAttribute("checked"));
        Assert.False(page.FindAll(".document-checks input")[1].HasAttribute("checked"));
        Assert.Equal(requests, Server.Requests);
        Assert.Equal(stored, Storage.Tab[Key]);
        Assert.DoesNotContain(Storage.Calls, call => call.Identifier.EndsWith(".setItem", StringComparison.Ordinal));
    }

    [Fact]
    public void Changing_the_tax_year_closes_the_checklist()
    {
        var page = OpenEvaluation(RepositoryCatalogs.Of(2026), RepositoryCatalogs.Of(2027));
        Button(page, ToChecklist).Click();

        Button(page, "Steuerjahr ändern").Click();

        Assert.Equal("Steuerjahr", Position(page));
        Assert.Equal([ChecklistTab, QuestionnaireTab], Document.Titles);

        page.Find("#steuerjahr-2026").Change(true);
        Continue(page);
        while (Heading(page) != "Deine Auswertung")
        {
            Continue(page);
        }

        Assert.Empty(page.FindAll("section.print-checklist"));
        Assert.Equal([ChecklistTab, QuestionnaireTab], Document.Titles);
    }

    [Fact]
    public void Deleting_the_data_closes_the_checklist()
    {
        var page = OpenEvaluation(RepositoryCatalogs.Of(2026));
        Button(page, ToChecklist).Click();

        Button(page, "Daten löschen").Click();
        Button(page, "Ja, löschen").Click();

        Assert.NotEqual(ChecklistTitle, Heading(page));
        Assert.Empty(page.FindAll("section.print-checklist"));
        Assert.Equal("Deine Antworten sind gelöscht.", page.Find(".status-message").TextContent);
        Assert.Equal([ChecklistTab, QuestionnaireTab], Document.Titles);
    }

    private IRenderedComponent<Fragebogen> OpenEvaluation(params TaxYearCatalog[] catalogs)
    {
        Server.Serve(includesUnverified: true, catalogs);
        Stored(File.ReadAllText(RepositoryLayout.PathOf(StatePath)));
        var page = Open();
        Assert.Equal("Deine Auswertung", Heading(page));
        return page;
    }
}
