using System.Collections.Concurrent;
using System.Text.Json;

using TaxBear.Tests.Shared;

using static TaxBear.E2E.Questionnaire;

namespace TaxBear.E2E;

/// <summary>
/// «Fehler melden» und «Abzug fehlt» im Browser (Task 5.2, AK-5.1; Entscheidungsprotokoll vom 2026-12-15). Die Tests fangen
/// <c>POST /api/feedback</c> im Browser ab und antworten selbst: So bleibt die Datenbank des Stacks leer, und das
/// Rate-Limiting stört wiederholte Läufe nicht. Den Weg bis in die Datenbank prüfen die Integrationstests in TaxBear.Web.Tests
/// und der Schritt «Feedback per CLI» der CI.
/// </summary>
public sealed class FeedbackTests(StackFixture stack)
{
    private const string Report = "Der Höchstbetrag stimmt hier nicht.";
    private const string MissingReport = "Es fehlt der Abzug für Velofahrten.";

    /// <summary>
    /// Persona 2 mit den eindeutigen Testwerten (Task 4.3): Die Meldung zur ersten Karte enthält genau Steuerjahr, Art, Abzug
    /// und Text, und kein Testwert verlässt den Browser, auch nicht mit der Meldung.
    /// </summary>
    [Fact]
    public async Task Report_on_a_card_sends_exactly_four_fields_and_no_answer_at_390_px_with_the_keyboard()
    {
        RequireDrafts(stack);
        var script = BrowserScript.Read($"datenschutz-{TaxYear}");
        Assert.NotEmpty(script.TestValues);
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var traffic = TrafficRecorder.Attach(context);
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        var posts = await AnswerFeedbackAsync(page, 204);
        await page.GotoAsync("/");
        await Link(page, "Zum Fragebogen").ClickAsync();
        await Expect(Card(page, ScriptPlayer.Cards(script, stack)[0].Title)).ToBeVisibleAsync();
        await ScriptPlayer.PlayAsync(page, stack, script);

        // Mit der Tastatur die erste Karte aufklappen (Spec 002, Task 2.6) und zu ihrem «Fehler melden»: Das Formular geht
        // auf, der Fokus liegt im Textfeld.
        var card = page.Locator("section.evaluation article.result-card").First;
        var ruleId = (await card.GetAttributeAsync("aria-labelledby"))!["abzug-".Length..];
        var report = card.Locator(".feedback > button");
        var title = await card.Locator("h4").TextContentAsync();
        await Expect(report).ToHaveAttributeAsync("aria-label", $"Fehler melden: {title}");
        await TabToAsync(page, title!, maxTabs: 100);
        await page.Keyboard.PressAsync("Enter");
        await Expect(card.Locator("h4 > .result-card-toggle")).ToHaveAttributeAsync("aria-expanded", "true");
        await TabToAsync(page, "Fehler melden", maxTabs: 100);
        await Expect(report).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(card.Locator("textarea")).ToBeFocusedAsync();
        await Expect(report).ToHaveAttributeAsync("aria-expanded", "true");
        await AssertNoHorizontalScrollingAsync(page);
        Assert.Empty(posts);

        await page.Keyboard.TypeAsync(Report);
        await page.Keyboard.PressAsync("Tab");
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Senden", Exact = true })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");

        var thanks = card.Locator("[role=status] p");
        await Expect(thanks).ToHaveTextAsync("Danke! Deine Meldung ist gespeichert.");
        await Expect(thanks).ToBeFocusedAsync();
        await Expect(card.Locator("form")).ToHaveCountAsync(0);
        AssertFields(Assert.Single(posts), "wrong", ruleId, Report);

        // Kein Testwert im Verkehr, auch nicht im Body der Meldung; ausser ihr nur GET.
        var sent = await traffic.SentAsync();
        var leaks = (
            from digits in script.TestValues.Select(PrivacyTests.Digits)
            from variant in PrivacyTests.Variants(digits)
            from item in sent
            where item.Contains(variant, StringComparison.Ordinal)
            select $"{variant} in «{item}»").ToList();
        Assert.True(leaks.Count == 0, string.Join(Environment.NewLine, leaks));
        Assert.Equal(
            ["POST"],
            traffic.Requests.Where(request => request.Method != "GET" && !PageObserver.IsUsage(request.Url)).Select(request => request.Method));
        Assert.Equal([.. CatalogRequests(stack), "/api/feedback", StackFixture.UsagePath], observer.ApiPaths.Distinct());
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>
    /// «Abzug fehlt» am Ende der Auswertung: Nimmt der Server keine Meldungen mehr an (429), bleibt der Text im Feld.
    /// «Abbrechen» schickt nichts und gibt den Fokus dem Knopf zurück.
    /// </summary>
    [Fact]
    public async Task Missing_deduction_keeps_the_text_when_the_server_declines_and_cancel_sends_nothing()
    {
        await using var context = await stack.NewContextAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        var page = await context.NewPageAsync();
        var observer = await PageObserver.AttachAsync(page);
        var posts = await AnswerFeedbackAsync(page, 429);
        await OpenReferenceEvaluationAsync(page);

        var missing = page.Locator("section.feedback-missing");
        await Expect(missing.GetByRole(AriaRole.Heading, new() { Name = "Fehlt ein Abzug?", Exact = true, Level = 3 })).ToBeVisibleAsync();
        var button = missing.Locator(".feedback > button");
        await page.Locator("footer.site-footer").GetByRole(AriaRole.Link, new() { Name = "Datenschutz", Exact = true }).FocusAsync();
        await TabToAsync(page, "Abzug fehlt", backwards: true);
        await Expect(button).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(missing.Locator("label")).ToHaveTextAsync("Welcher Abzug fehlt?");
        await Expect(missing.Locator("textarea")).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync(MissingReport);
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Enter");

        var failure = missing.Locator(".feedback-failure");
        await Expect(failure).ToHaveTextAsync("Im Moment nimmt TaxBear keine weiteren Meldungen an. Bitte versuch es in ein paar Minuten noch einmal.");
        await Expect(failure).ToBeFocusedAsync();
        await Expect(missing.Locator("textarea")).ToHaveValueAsync(MissingReport);
        AssertFields(Assert.Single(posts), "missing", null, MissingReport);

        await TabToAsync(page, "Abbrechen");
        await page.Keyboard.PressAsync("Enter");
        await Expect(missing.Locator("form")).ToHaveCountAsync(0);
        await Expect(button).ToBeFocusedAsync();
        await Expect(button).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Single(posts);
        await AssertNoHorizontalScrollingAsync(page);
        Assert.Empty(observer.CspViolations);
        Assert.Empty(observer.PageErrors);
    }

    /// <summary>Genau die vier Felder als JSON, im Steuerjahr der Tests.</summary>
    private static void AssertFields(FeedbackPost post, string kind, string? ruleId, string message)
    {
        Assert.Equal("POST", post.Method);
        Assert.Equal("application/json; charset=utf-8", post.ContentType);
        using var json = JsonDocument.Parse(post.Body);
        var root = json.RootElement;
        Assert.Equal(["year", "kind", "ruleId", "message"], root.EnumerateObject().Select(property => property.Name));
        Assert.Equal(TaxYear, root.GetProperty("year").GetInt32());
        Assert.Equal(kind, root.GetProperty("kind").GetString());
        Assert.Equal(ruleId is null ? JsonValueKind.Null : JsonValueKind.String, root.GetProperty("ruleId").ValueKind);
        Assert.Equal(ruleId, root.GetProperty("ruleId").GetString());
        Assert.Equal(message, root.GetProperty("message").GetString());
    }

    /// <summary>Fängt <c>POST /api/feedback</c> der Seite ab und antwortet mit dem Status; gibt die Meldungen zurück.</summary>
    private static async Task<ConcurrentQueue<FeedbackPost>> AnswerFeedbackAsync(IPage page, int status)
    {
        var posts = new ConcurrentQueue<FeedbackPost>();
        await page.RouteAsync("**/api/feedback", async route =>
        {
            var request = route.Request;
            posts.Enqueue(new FeedbackPost(request.Method, await request.HeaderValueAsync("content-type"), request.PostData ?? string.Empty));
            await route.FulfillAsync(status == 204
                ? new RouteFulfillOptions { Status = status }
                : new RouteFulfillOptions
                {
                    Status = status,
                    ContentType = "application/problem+json",
                    Body = $$"""{"title":"Zu viele Anfragen. Bitte versuch es später noch einmal.","status":{{status}}}""",
                });
        });
        return posts;
    }

    private sealed record FeedbackPost(string Method, string? ContentType, string Body);
}
