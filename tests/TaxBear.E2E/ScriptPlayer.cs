using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Spielt ein Drehbuch aus <c>tests/TaxBear.E2E/Data/drehbuecher</c> im Browser ab (Task 001/4.3; Spec 002, Task 4.4; Plan 002,
/// Entscheidungsprotokoll vom 2026-12-21): Schritt für Schritt die Stelle prüfen, z. B. «Haushalt, Frage 2 von 4», klicken
/// und tippen wie im Drehbuch, «Weiter». Bietet der Stack nur ein Steuerjahr an, fehlt die Karte zum Steuerjahr; die Stellen
/// der übrigen Schritte bleiben gleich, denn sie zählen nur die Schritte ihrer Karte.
/// </summary>
internal static class ScriptPlayer
{
    /// <summary>Die Überschrift der Auswertung im letzten Schritt.</summary>
    public static ILocator EvaluationHeading(IPage page) =>
        page.GetByRole(AriaRole.Heading, new() { Name = "Deine Auswertung", Exact = true, Level = 2 });

    /// <summary>Die Karten des Drehbuchs, die der Stack zeigt.</summary>
    public static IReadOnlyList<ScriptCard> Cards(BrowserScript script, StackFixture stack) =>
        stack.OfferedTaxYears.Count > 1 ? script.Cards : [.. script.Cards.Where(card => card.Key != BrowserScript.TaxYearKey)];

    /// <summary>
    /// Beantwortet ab dem ersten Schritt alle Schritte bis zur Auswertung; gibt zurück, durch wie viele Karten der Weg ging
    /// (Spec 001, AK-2.4).
    /// </summary>
    public static async Task<int> PlayAsync(IPage page, StackFixture stack, BrowserScript script)
    {
        var cards = Cards(script, stack);
        foreach (var step in cards.SelectMany(card => card.Steps))
        {
            await ExpectStepAsync(page, step.Position);
            foreach (var action in step.Actions)
            {
                await DoAsync(page, action);
            }

            await Weiter(page).ClickAsync();
        }

        await Expect(EvaluationHeading(page)).ToBeVisibleAsync();
        return cards.Count;
    }

    /// <summary>Die Auswertung auf der Seite, je Abzug bzw. Tippkarte eine Zeile wie im Drehbuch.</summary>
    public static async Task<IReadOnlyList<string>> EvaluationAsync(IPage page)
    {
        // Je Karte zuerst der Titel der Gruppe, dann die Texte der Karte; die Zeile setzt BrowserScript.Line zusammen.
        var cards = await page.EvaluateAsync<string[][]>(
            """
            selector => [...document.querySelectorAll('.result-group')].flatMap(group => {
                const title = group.querySelector('h3').textContent.trim();
                return [...group.querySelectorAll('.result-card')].map(card =>
                    [title, ...[...card.querySelectorAll(selector)].map(element => element.textContent.trim())]);
            })
            """,
            BrowserScript.EvaluationSelector);
        return [.. cards.Select(card => BrowserScript.Line(card[0], card.Skip(1)))];
    }

    private static async Task DoAsync(IPage page, string action)
    {
        var (verb, id, text) = ScriptAction.Parse(action);
        var element = page.Locator($"[id='{id}']");
        if (verb == ScriptAction.CheckVerb)
        {
            await element.CheckAsync();
            return;
        }

        // Blazor liest ein Eingabefeld bei «change», wie nach Tab oder einem Klick daneben.
        await element.FillAsync(text!);
        await element.BlurAsync();
    }
}
