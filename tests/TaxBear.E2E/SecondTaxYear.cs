using System.Text.Json.Nodes;

namespace TaxBear.E2E;

/// <summary>
/// Ein zweites Steuerjahr für die Tests, die zwei brauchen (Wahl des Steuerjahrs, Tastatur, Barrierefreiheit), bis Task
/// 001/1.11b den Entwurf 2027 füllt (Spec 002, plan.md, Abschnitt 2): Bietet der Stack nur ein Steuerjahr an, liefert die
/// Seite auf <c>/api/catalog</c> zusätzlich das folgende Jahr und auf <c>/api/catalog/&lt;jahr&gt;</c> dafür den Katalog des
/// angebotenen Jahres. Bietet der Stack schon mehrere an, ändert der Helfer nichts; dann entfällt das Einspielen von selbst.
/// </summary>
internal static class SecondTaxYear
{
    /// <summary>
    /// Richtet das Einspielen auf der Seite ein, bevor sie den Fragebogen öffnet, und gibt die Steuerjahre zurück, die der
    /// Browser danach sieht.
    /// </summary>
    public static async Task<IReadOnlyList<int>> RouteAsync(IPage page, StackFixture stack)
    {
        if (stack.OfferedTaxYears.Count > 1)
        {
            return stack.OfferedTaxYears;
        }

        var offered = stack.OfferedTaxYears[0];
        var added = offered + 1;
        using var client = new HttpClient { BaseAddress = stack.BaseUrl };
        var cancellation = TestContext.Current.CancellationToken;
        var index = JsonNode.Parse(await client.GetStringAsync("/api/catalog", cancellation))!;
        var catalog = JsonNode.Parse(await client.GetStringAsync($"/api/catalog/{offered}", cancellation))!;

        var years = index["years"]!.AsArray();
        var copy = years[0]!.DeepClone();
        copy["taxYear"] = added;
        years.Add(copy);
        catalog["taxYear"] = added;

        await page.RouteAsync("**/api/catalog", route => route.FulfillAsync(Json(index)));
        await page.RouteAsync($"**/api/catalog/{added}", route => route.FulfillAsync(Json(catalog)));
        return [offered, added];
    }

    private static RouteFulfillOptions Json(JsonNode body) =>
        new() { Status = 200, ContentType = "application/json; charset=utf-8", Body = body.ToJsonString() };
}
