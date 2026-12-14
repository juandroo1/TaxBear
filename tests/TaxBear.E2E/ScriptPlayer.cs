using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Spielt ein Drehbuch aus <c>tests/TaxBear.E2E/Data/drehbuecher</c> im Browser ab (Task 4.3; Entscheidungsprotokoll vom
/// 2026-12-14): Karte für Karte Titel und «Karte X von Y» prüfen, klicken und tippen wie im Drehbuch, «Weiter». Bietet der
/// Stack nur ein Steuerjahr an, fehlt die Karte zum Steuerjahr, und die übrigen Karten zählen eins weniger.
/// </summary>
internal static partial class ScriptPlayer
{
    /// <summary>Die Überschrift der Auswertung im letzten Schritt.</summary>
    public static ILocator EvaluationHeading(IPage page) =>
        page.GetByRole(AriaRole.Heading, new() { Name = "Deine Auswertung", Exact = true, Level = 2 });

    /// <summary>Die Karten des Drehbuchs, die der Stack zeigt.</summary>
    public static IReadOnlyList<ScriptCard> Cards(BrowserScript script, StackFixture stack) =>
        stack.OfferedTaxYears.Count > 1 ? script.Cards : [.. script.Cards.Where(card => card.Key != BrowserScript.TaxYearKey)];

    /// <summary>Beantwortet ab der ersten Karte alle Karten bis zur Auswertung; gibt zurück, wie viele Karten es waren.</summary>
    public static async Task<int> PlayAsync(IPage page, StackFixture stack, BrowserScript script)
    {
        var cards = Cards(script, stack);
        var missing = script.Cards.Count - cards.Count;
        foreach (var card in cards)
        {
            await Expect(Card(page, card.Title)).ToBeVisibleAsync();
            if (card.Progress is { } progress)
            {
                await Expect(page.Locator("#fortschritt")).ToHaveTextAsync(Shifted(progress, missing));
            }

            foreach (var action in card.Actions)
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

    /// <summary>«Karte 3 von 10» ohne die fehlende Karte zum Steuerjahr: «Karte 2 von 9».</summary>
    private static string Shifted(string progress, int missing)
    {
        if (missing == 0)
        {
            return progress;
        }

        var match = ProgressPattern().Match(progress);
        Assert.True(match.Success, $"Unbekannter Fortschritt im Drehbuch: «{progress}».");
        var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture) - missing;
        var total = int.Parse(match.Groups["total"].Value, CultureInfo.InvariantCulture) - missing;
        return string.Create(CultureInfo.InvariantCulture, $"Karte {number} von {total}");
    }

    [GeneratedRegex(@"^Karte (?<number>\d+) von (?<total>\d+)$")]
    private static partial Regex ProgressPattern();
}
