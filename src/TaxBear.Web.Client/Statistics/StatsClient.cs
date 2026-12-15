using System.Net.Http.Json;

using Microsoft.AspNetCore.Components.WebAssembly.Http;

using TaxBear.Domain.Statistics;

namespace TaxBear.Web.Client.Statistics;

/// <summary>
/// Schickt die Nachrichten für die Nutzungszahlen an <c>POST /api/stats/event</c> (Task 5.3, AK-8.3; Entscheidungsprotokoll
/// vom 2026-12-15): nur das Ereignis, ohne Cookie und ohne dass der Fragebogen auf die Antwort wartet. Scheitert eine
/// Nachricht, versucht der Client es nicht noch einmal und zeigt nichts an.
/// </summary>
public sealed class StatsClient(HttpClient http)
{
    public const string Path = "api/stats/event";

    /// <summary>Schickt die Nachricht im Hintergrund.</summary>
    public void Report(string usageEvent) => _ = SendAsync(usageEvent);

    private async Task SendAsync(string usageEvent)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, Path)
            {
                Content = JsonContent.Create(new UsageEvent(usageEvent), UsageEventJsonContext.Default.UsageEvent),
            };

            // Ohne Cookie: Der Server soll eine Nachricht keinem Browser zuordnen können, auch nicht über das Cookie gegen
            // CSRF (Entscheidungsprotokoll vom 2026-12-15, Task 5.3).
            request.SetBrowserRequestCredentials(BrowserRequestCredentials.Omit);
            using var response = await http.SendAsync(request);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Ohne Zähler läuft der Fragebogen weiter; die Person merkt nichts davon.
        }
    }
}
