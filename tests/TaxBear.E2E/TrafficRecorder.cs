using System.Collections.Concurrent;
using System.Text;

namespace TaxBear.E2E;

/// <summary>
/// Zeichnet alles auf, was der Browser in einem Kontext verschickt (Task 4.3; plan.md, Abschnitt 6): je Request Methode,
/// Adresse, alle Header (auch Cookies) und Body, dazu die WebSockets einer Seite mit ihren Frames.
/// </summary>
internal sealed class TrafficRecorder
{
    private readonly ConcurrentQueue<(IRequest Request, Task<Dictionary<string, string>> Headers)> requests = new();
    private readonly ConcurrentQueue<string> webSocketUrls = new();
    private readonly ConcurrentQueue<string> frames = new();

    private TrafficRecorder()
    {
    }

    /// <summary>Wie viele Requests der Browser bisher geschickt hat.</summary>
    public int Count => requests.Count;

    public IReadOnlyList<IRequest> Requests => [.. requests.Select(entry => entry.Request)];

    public IReadOnlyList<string> WebSocketUrls => webSocketUrls.ToArray();

    /// <summary>Beobachtet alle Requests des Kontexts, auch nach einem Reload oder auf neuen Seiten.</summary>
    public static TrafficRecorder Attach(IBrowserContext context)
    {
        var recorder = new TrafficRecorder();
        // Alle Header, auch die Cookies, liefert Playwright nur asynchron; der Abruf beginnt, solange der Request lebt.
        context.Request += (_, request) => recorder.requests.Enqueue((request, request.AllHeadersAsync()));
        return recorder;
    }

    /// <summary>Alle Header eines aufgezeichneten Requests, auch die Cookies, wie sie der Browser verschickt hat.</summary>
    public Task<Dictionary<string, string>> HeadersAsync(IRequest request) =>
        requests.Single(entry => ReferenceEquals(entry.Request, request)).Headers;

    /// <summary>Beobachtet die WebSockets einer Seite und ihre Frames in beide Richtungen.</summary>
    public void Watch(IPage page) =>
        page.WebSocket += (_, socket) =>
        {
            webSocketUrls.Enqueue(socket.Url);
            socket.FrameSent += (_, frame) => frames.Enqueue(Payload(frame));
            socket.FrameReceived += (_, frame) => frames.Enqueue(Payload(frame));
        };

    /// <summary>
    /// Alles Verschickte als Texte: je Request Methode und Adresse (auch entschlüsselt), jeder Header und der Body, dazu
    /// die Frames der WebSockets.
    /// </summary>
    public async Task<IReadOnlyList<string>> SentAsync()
    {
        var sent = new List<string>();
        foreach (var (request, headers) in requests)
        {
            sent.Add($"{request.Method} {request.Url}");
            sent.Add(Uri.UnescapeDataString(request.Url));
            sent.AddRange((await headers).Select(header => $"{header.Key}: {header.Value}"));
            if (request.PostDataBuffer is { } body)
            {
                sent.Add(Encoding.UTF8.GetString(body));
            }
        }

        sent.AddRange(frames);
        return sent;
    }

    private static string Payload(IWebSocketFrame frame) => frame.Text ?? Encoding.UTF8.GetString(frame.Binary ?? []);
}
