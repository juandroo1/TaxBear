using System.Globalization;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// Datenschutztest mit eindeutigen Testwerten (Task 4.3; spec.md und plan.md, je Abschnitt 6; AK-7.2; Entscheidungsprotokoll
/// vom 2026-12-14): Persona 2 gibt statt ihrer Beträge sechsstellige Werte ein, die in keinem Katalog vorkommen. Keiner
/// davon darf den Browser verlassen. Beim Beantworten schickt der Browser nur die Nachrichten «started» und «completed» für
/// die Nutzungszahlen, ohne Cookie; dieser Test lässt sie bis zum Server durch (Task 5.3, AK-8.3; Entscheidungsprotokoll
/// vom 2026-12-15).
/// </summary>
public sealed class PrivacyTests(StackFixture stack)
{
    /// <summary>Tausendertrennzeichen, mit denen ein Testwert im Verkehr auftauchen könnte.</summary>
    private static readonly string[] Separators = ["'", "’", " ", " ", " ", " ", ",", "."];

    [Fact]
    public async Task Answers_with_unique_test_values_never_leave_the_browser()
    {
        RequireDrafts(stack);
        var script = BrowserScript.Read($"datenschutz-{TaxYear}");
        Assert.NotEmpty(script.TestValues);
        await using var context = await stack.NewContextAsync(interceptUsage: false);
        var traffic = TrafficRecorder.Attach(context);
        var page = await context.NewPageAsync();
        traffic.Watch(page);
        var observer = await PageObserver.AttachAsync(page);

        // Über die Startseite zum Fragebogen; erst wenn alles geladen ist, beginnt die Person zu antworten.
        await page.GotoAsync("/");
        await Link(page, "Zum Fragebogen").ClickAsync();
        await Expect(Card(page, ScriptPlayer.Cards(script, stack)[0].Title)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var loaded = traffic.Count;

        // Alle Karten bis zur Auswertung, dann die Checkliste: nur die zwei Nachrichten für die Nutzungszahlen.
        await ScriptPlayer.PlayAsync(page, stack, script);
        Assert.Equal(script.Evaluation, await ScriptPlayer.EvaluationAsync(page));
        await Button(page, "Checkliste zum Drucken").ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Checkliste für deine Steuererklärung", Level = 2 })).ToBeVisibleAsync();
        await Button(page, "Zurück zur Auswertung").ClickAsync();
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToBeVisibleAsync();
        await observer.WaitForUsageEventsAsync(2);
        var answering = traffic.Requests.Skip(loaded).ToList();
        Assert.True(
            answering.All(request => PageObserver.IsUsage(request.Url)),
            $"Beim Beantworten hat der Browser Requests geschickt: {string.Join(", ", answering.Select(request => request.Url))}");
        Assert.Equal([Started, Completed], answering.Select(request => request.PostData));

        // Ohne Cookie bis zum Server, der sie mit 204 annimmt. Gegenprobe: Den Index holt der Browser mit dem
        // Antiforgery-Cookie; den Nachrichten fehlt es also wegen «credentials: omit».
        foreach (var request in answering)
        {
            Assert.Equal("POST", request.Method);
            Assert.DoesNotContain("cookie", (await traffic.HeadersAsync(request)).Keys);
            Assert.Equal(204, (await request.ResponseAsync())?.Status);
        }

        var index = traffic.Requests.First(request => !request.Url.StartsWith("data:", StringComparison.Ordinal) && new Uri(request.Url).AbsolutePath == "/api/catalog");
        Assert.Contains(".AspNetCore.Antiforgery.", (await traffic.HeadersAsync(index)).GetValueOrDefault("cookie"), StringComparison.Ordinal);

        // Auf dem Gerät speichern, neu laden, zur Startseite und zurück: Die Antworten kommen aus dem Speicher, und der
        // Browser zählt den Fragebogen nicht noch einmal.
        await SaveBox(page).CheckAsync();
        await page.ReloadAsync();
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToBeVisibleAsync();
        await Link(page, "Zur Startseite").ClickAsync();
        await Expect(StartPageHeading(page)).ToBeVisibleAsync();
        await Link(page, "Zum Fragebogen").ClickAsync();
        await Expect(ScriptPlayer.EvaluationHeading(page)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Equal([Started, Completed], observer.UsageEvents);

        // Gegenprobe: Die Testwerte stehen im Browser, im sessionStorage, im localStorage und auf der Seite.
        var tab = await StoredAsync(page, "sessionStorage");
        var device = await StoredAsync(page, "localStorage");
        var shown = await page.Locator("main").InnerTextAsync();
        foreach (var digits in script.TestValues.Select(Digits))
        {
            Assert.Contains(digits, tab, StringComparison.Ordinal);
            Assert.Contains(digits, device, StringComparison.Ordinal);
            Assert.Contains(Grouped(digits, "'"), shown, StringComparison.Ordinal);
        }

        // Im Verkehr dagegen nirgends: nicht in Adressen, Headern, Bodys oder WebSocket-Frames.
        var sent = await traffic.SentAsync();
        var leaks = (
            from digits in script.TestValues.Select(Digits)
            from variant in Variants(digits)
            from item in sent
            where item.Contains(variant, StringComparison.Ordinal)
            select $"{variant} in «{item}»").ToList();
        Assert.True(leaks.Count == 0, string.Join(Environment.NewLine, leaks));

        // An den eigenen Origin nur GET ausser den zwei Nachrichten, keine SignalR-Verbindung, an die API nur der Index, die
        // Kataloge und die Nachrichten.
        Assert.Empty(traffic.WebSocketUrls);
        Assert.All(traffic.Requests.Where(request => !PageObserver.IsUsage(request.Url)), request => Assert.Equal("GET", request.Method));
        Assert.All(traffic.Requests, request => Assert.True(
            request.Url.StartsWith("data:", StringComparison.Ordinal) || new Uri(request.Url).GetLeftPart(UriPartial.Authority) == stack.Origin,
            $"Request an fremden Origin: {request.Url}"));
        Assert.DoesNotContain(traffic.Requests, request => request.Url.Contains("/_blazor", StringComparison.Ordinal));
        Assert.Equal([.. CatalogRequests(stack), StackFixture.UsagePath], observer.ApiPaths.Distinct().ToList());
        Assert.Equal(2, observer.ApiPaths.Count(path => path == StackFixture.UsagePath));
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);

        // Cookies: nur das technisch notwendige Antiforgery-Cookie, nur für die Sitzung (AK-7.2).
        var cookie = Assert.Single(await context.CookiesAsync());
        Assert.StartsWith(".AspNetCore.Antiforgery.", cookie.Name, StringComparison.Ordinal);
        Assert.Equal(-1, cookie.Expires);
        Assert.True(cookie.HttpOnly);
        Assert.Equal(SameSiteAttribute.Strict, cookie.SameSite);
    }

    internal static string Digits(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Der Testwert ohne Trennzeichen und mit jedem Tausendertrennzeichen.</summary>
    internal static IEnumerable<string> Variants(string digits) => [digits, .. Separators.Select(separator => Grouped(digits, separator))];

    /// <summary>Die Ziffern in Dreiergruppen, z. B. 913'579.</summary>
    private static string Grouped(string digits, string separator)
    {
        var groups = new List<string>();
        for (var end = digits.Length; end > 0; end -= 3)
        {
            groups.Insert(0, digits[Math.Max(0, end - 3)..end]);
        }

        return string.Join(separator, groups);
    }
}
