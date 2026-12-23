using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Fehlermeldungen im Fragebogen: Der erste Klick auf «Weiter» nach dem Korrigieren zählt (Spec 001, Task 6.4c;
/// Entscheidungsprotokoll vom 2026-12-22).
/// </summary>
public sealed class ErrorMessageTests(StackFixture stack)
{
    /// <summary>
    /// Ein Textfeld gibt seine Eingabe erst beim Verlassen weiter, also zwischen Drücken und Loslassen auf «Weiter». Der
    /// Knopf darf dabei nicht wegrutschen. Maus und Finger drücken hier an einer festen Stelle, wie ein Mensch.
    /// </summary>
    [Theory]
    [InlineData(1280, 800, false)]
    [InlineData(390, 844, false)]
    [InlineData(390, 844, true)]
    public async Task First_click_on_continue_counts_after_correcting_a_number(int width, int height, bool touch)
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height }, HasTouch = touch });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/fragebogen");
        await StartAsync(page, stack);
        await AnswerSteuerpflichtAsync(page);
        await page.Locator("#q-zivilstand-household-single").CheckAsync();
        await Weiter(page).ClickAsync();
        await page.Locator("#q-wohnsituation-household-alone").CheckAsync();
        await Weiter(page).ClickAsync();
        await ExpectStepAsync(page, "Haushalt, Frage 3 von 4");

        await Weiter(page).ClickAsync();
        await Expect(page.Locator(".error-summary")).ToBeFocusedAsync();
        await page.Locator("#q-kinder-household").PressSequentiallyAsync("0");
        await Weiter(page).ScrollIntoViewIfNeededAsync();
        var box = await Weiter(page).BoundingBoxAsync();
        Assert.NotNull(box);
        var (x, y) = (box.X + (box.Width / 2), box.Y + (box.Height / 2));
        if (touch)
        {
            await page.Touchscreen.TapAsync(x, y);
        }
        else
        {
            await page.Mouse.MoveAsync(x, y);
            await page.Mouse.DownAsync();
            await page.WaitForTimeoutAsync(90);
            await page.Mouse.UpAsync();
        }

        await ExpectStepAsync(page, "Haushalt, Frage 4 von 4");
        await Expect(page.Locator(".error-summary")).ToHaveCountAsync(0);
    }
}
