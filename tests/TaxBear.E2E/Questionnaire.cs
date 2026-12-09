namespace TaxBear.E2E;

/// <summary>Bedienung des Platzhalter-Fragebogens und der Startseite in den Tests.</summary>
internal static class Questionnaire
{
    public static ILocator Weiter(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Weiter", Exact = true });

    public static ILocator Zurueck(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Zurück", Exact = true });

    public static ILocator StartPageHeading(IPage page) =>
        page.GetByRole(AriaRole.Heading, new() { Name = "TaxBear", Exact = true });

    public static ILocator Link(IPage page, string name) => page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    public static Task ExpectStepAsync(IPage page, int step) =>
        Expect(page.GetByText($"Schritt {step}", new() { Exact = true })).ToBeVisibleAsync();

    /// <summary>Klickt «Weiter», bis der Schritt erreicht ist. Der Klick wartet, bis die Seite interaktiv ist.</summary>
    public static async Task GoToStepAsync(IPage page, int step)
    {
        await ExpectStepAsync(page, 1);
        for (var current = 2; current <= step; current++)
        {
            await Weiter(page).ClickAsync();
            await ExpectStepAsync(page, current);
        }
    }
}
