using System.Net;
using System.Net.Http.Json;

using TaxBear.Domain.Feedback;

namespace TaxBear.Web.Client.Feedback;

/// <summary>Wie das Senden einer Meldung ausging.</summary>
public enum FeedbackResult
{
    /// <summary>Der Server hat die Meldung gespeichert.</summary>
    Saved,

    /// <summary>Der Server nimmt im Moment keine weiteren Meldungen an (Rate-Limiting, 429).</summary>
    TooMany,

    /// <summary>Kein Server, ein Fehler oder eine abgelehnte Meldung.</summary>
    Failed,
}

/// <summary>
/// Schickt eine Meldung an <c>POST /api/feedback</c> (Task 5.2, AK-5.1): erst auf «Senden» und mit genau Text, Art,
/// Abzug und Steuerjahr, nie mit Antworten aus dem Fragebogen.
/// </summary>
public sealed class FeedbackClient(HttpClient http)
{
    public async Task<FeedbackResult> SendAsync(FeedbackSubmission submission)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/feedback", submission, FeedbackJsonContext.Default.FeedbackSubmission);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return FeedbackResult.TooMany;
            }

            return response.IsSuccessStatusCode ? FeedbackResult.Saved : FeedbackResult.Failed;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return FeedbackResult.Failed;
        }
    }
}
