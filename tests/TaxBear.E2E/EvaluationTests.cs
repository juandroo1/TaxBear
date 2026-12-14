using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Die Auswertung im Browser (Task 4.1; AK-3.1 bis AK-3.5): aus dem gespeicherten Stand des Referenzfalls, auf 390 px ohne
/// horizontales Scrollen, die Angaben mit der Tastatur aufklappbar, ohne CSP-Verstösse und ohne weitere Requests an die API.
/// Den ganzen Fragebogen mit Personas bis zur Auswertung gehen die Tests aus Task 4.3 durch.
/// </summary>
public sealed class EvaluationTests(StackFixture stack)
{
    /// <summary>
    /// Der Stand nach dem Referenzfall, wie ihn der Client in den sessionStorage schreibt; EvaluationPageTests in
    /// TaxBear.Web.Tests hält die Datei aktuell.
    /// </summary>
    private const string StoredStatePath = "tests/TaxBear.E2E/Data/referenzfall-2026.json";

    [Fact]
    public async Task Evaluation_opens_from_the_stored_state_and_works_with_the_keyboard_at_390_px()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        await page.GotoAsync("/");
        await page.EvaluateAsync(
            "state => sessionStorage.setItem('taxbear.fragebogen', state)",
            await File.ReadAllTextAsync(RepositoryLayout.PathOf(StoredStatePath), TestContext.Current.CancellationToken));

        await Link(page, "Zum Fragebogen").ClickAsync();

        await Expect(Card(page, "Deine Auswertung")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Wahrscheinlich möglich", Exact = true, Level = 3 })).ToBeVisibleAsync();
        await Expect(Card(page, "Deine Antworten")).ToBeVisibleAsync();
        await AssertNoHorizontalScrollingAsync(page);

        // Die Angaben zum ersten Abzug mit Enter aufklappen; die Links der Quellen öffnen einen neuen Tab.
        await TabToAsync(page, "Bedingungen, Belege und Quellen");
        await page.Keyboard.PressAsync("Enter");
        var details = page.Locator("details.result-details[open]");
        await Expect(details).ToHaveCountAsync(1);
        var link = details.Locator(".source-list a").First;
        await Expect(link).ToHaveAttributeAsync("target", "_blank");
        await Expect(link).ToHaveAttributeAsync("rel", "noopener noreferrer");
        await AssertNoHorizontalScrollingAsync(page);

        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
        Assert.Equal(CatalogRequests(stack), observer.ApiPaths);
    }
}
