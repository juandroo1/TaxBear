using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>Bedienung nur mit der Tastatur auf Smartphone-Breite (CLAUDE.md, Barrierefreiheit; spec.md, Abschnitt 6).</summary>
public sealed class KeyboardTests(StackFixture stack)
{
    [Fact]
    public async Task Start_page_and_questionnaire_work_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Zum Fragebogen");
        await page.Keyboard.PressAsync("Enter");
        await Expect(Weiter(page)).ToBeVisibleAsync();
        await AssertNoHorizontalScrollingAsync(page);

        await TabToAsync(page, "Weiter");
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, 2);

        await page.Keyboard.PressAsync("Shift+Tab");
        Assert.Equal("Zurück", await FocusedTextAsync(page));
        await page.Keyboard.PressAsync("Enter");
        await ExpectStepAsync(page, 1);

        await TabToAsync(page, "Zur Startseite");
        await page.Keyboard.PressAsync("Enter");
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
    }

    private static async Task TabToAsync(IPage page, string text, int maxTabs = 20)
    {
        for (var tab = 0; tab < maxTabs; tab++)
        {
            await page.Keyboard.PressAsync("Tab");
            if (await FocusedTextAsync(page) == text)
            {
                return;
            }
        }

        Assert.Fail($"«{text}» ist mit Tab nicht erreichbar.");
    }

    private static Task<string> FocusedTextAsync(IPage page) =>
        page.EvaluateAsync<string>("() => document.activeElement?.textContent?.trim() ?? ''");

    private static async Task AssertNoHorizontalScrollingAsync(IPage page) =>
        Assert.True(
            await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"),
            "Die Seite scrollt auf 390 px horizontal.");
}
