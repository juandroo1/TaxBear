using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Der Referenzfall und die Personas 1 bis 4 im Browser (Task 4.3; AK-2.4; Entscheidungsprotokoll vom 2026-12-14): ohne
/// Beträge Schritt für Schritt nach ihrem Drehbuch bis zur Auswertung (Spec 002, Task 4.4), mit höchstens 12 Karten für
/// den Referenzfall und 25 je Persona; die Karte zum Steuerjahr zählt mit, wenn der Stack mehrere Steuerjahre anbietet. Die Auswertung im Browser
/// zeigt dieselben Gruppen, Abzüge, Spalten und Tipps wie in den bUnit-Tests. Ausser den Katalogen schickt der Browser nur
/// die Nachrichten «started» und «completed» für die Nutzungszahlen (Task 5.3).
/// </summary>
public sealed class PersonaTests(StackFixture stack)
{
    private const int ReferenceCaseLimit = 12;
    private const int PersonaLimit = 25;

    [Theory]
    [InlineData("referenzfall", ReferenceCaseLimit)]
    [InlineData("persona-1-nina", PersonaLimit)]
    [InlineData("persona-2-marco-lea", PersonaLimit)]
    [InlineData("persona-3-sara", PersonaLimit)]
    [InlineData("persona-4-luca", PersonaLimit)]
    public async Task Case_reaches_the_evaluation_with_few_cards(string name, int limit)
    {
        RequireDrafts(stack);
        var script = BrowserScript.Read($"{name}-{TaxYear}");
        Assert.Empty(script.TestValues);
        await using var context = await stack.NewContextAsync();
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/fragebogen");

        var cards = await ScriptPlayer.PlayAsync(page, stack, script);

        Assert.True(cards <= limit, $"{name}: {cards} Karten, erlaubt sind {limit}.");
        Assert.Equal(script.Evaluation, await ScriptPlayer.EvaluationAsync(page));
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        await observer.WaitForUsageEventsAsync(2);
        Assert.Equal([Started, Completed], observer.UsageEvents);
        Assert.Equal([.. CatalogRequests(stack), StackFixture.UsagePath, StackFixture.UsagePath], observer.ApiPaths);
    }
}
