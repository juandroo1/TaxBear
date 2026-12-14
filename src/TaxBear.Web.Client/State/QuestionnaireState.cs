using System.Text.Json;

using Microsoft.JSInterop;

using TaxBear.Domain.Answers;

namespace TaxBear.Web.Client.State;

/// <summary>
/// Zustand des Fragebogens (Entscheidungsprotokoll vom 2026-12-14, Task 3.2): Steuerjahr, aktuelle Karte, besuchte
/// Karten und die Antworten. Er lebt im WebAssembly-Client und wird im sessionStorage des Tabs gespiegelt, damit er einen
/// Reload übersteht und mit dem Tab verschwindet (AK-2.6). Gelesen wird einmal je Laufzeit des Clients; danach gilt der
/// Arbeitsspeicher. Antworten auf ausgeblendete Fragen bleiben erhalten; die Regeln bekommen nur die sichtbaren.
/// </summary>
public sealed class QuestionnaireState(IJSRuntime js)
{
    public const string StorageKey = "taxbear.fragebogen";

    private readonly HashSet<string> visited = new(StringComparer.Ordinal);
    private bool loaded;

    /// <summary>Das gewählte Steuerjahr; <c>null</c>, solange die Person keines gewählt hat.</summary>
    public int? TaxYear { get; private set; }

    /// <summary>Die aktuelle Stelle im Fragebogen, z. B. <c>erwerb@person:1</c>; <c>null</c> am Anfang.</summary>
    public string? Position { get; private set; }

    /// <summary>Karten, die die Person mit «Weiter» abgeschlossen hat, z. B. <c>haushalt@household</c>.</summary>
    public IReadOnlySet<string> Visited => visited;

    /// <summary>Alle Antworten, auch auf Fragen, die zurzeit ausgeblendet sind; immer mit mindestens einer Person.</summary>
    public TaxpayerProfile Answers { get; private set; } = StoredQuestionnaire.EmptyAnswers;

    /// <summary>Liest den gespiegelten Zustand einmal je Laufzeit des Clients; danach gilt der Arbeitsspeicher.</summary>
    public async Task LoadAsync()
    {
        if (loaded)
        {
            return;
        }

        var json = await js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
        var stored = StoredQuestionnaire.Read(json);
        TaxYear = stored.TaxYear;
        Position = stored.Position;
        Answers = stored.Answers;
        visited.Clear();
        visited.UnionWith(stored.Visited);
        loaded = true;
    }

    public void SetTaxYear(int? taxYear) => TaxYear = taxYear;

    public void SetPosition(string? position) => Position = position;

    public void SetAnswers(TaxpayerProfile answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        Answers = answers;
    }

    public void MarkVisited(string card) => visited.Add(card);

    /// <summary>Spiegelt den Zustand in den sessionStorage.</summary>
    public async Task SaveAsync()
    {
        var json = StoredQuestionnaire.Write(new StoredQuestionnaire(TaxYear, Position, [.. visited.Order(StringComparer.Ordinal)], Answers));
        await js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, json);
    }
}

/// <summary>
/// Der Zustand im sessionStorage, Format Version 1: <c>{"version":1,"taxYear":2026,"position":"…","visited":[…],
/// "answers":{…}}</c>, die Antworten im Format der Fallbeispiele (<see cref="ProfileJson"/>). Ein beschädigter Eintrag
/// oder eine andere Version heisst Neustart.
/// </summary>
public sealed record StoredQuestionnaire(int? TaxYear, string? Position, IReadOnlyList<string> Visited, TaxpayerProfile Answers)
{
    public const int Version = 1;

    /// <summary>Antworten am Anfang: eine Person ohne Antworten, wie im Durchgang durch die Fragen.</summary>
    public static TaxpayerProfile EmptyAnswers { get; } = new() { Persons = [new PersonAnswers()] };

    public static StoredQuestionnaire Empty { get; } = new(null, null, [], EmptyAnswers);

    /// <summary>Liest den Eintrag; ohne Eintrag, beschädigt oder in einer anderen Version der leere Zustand.</summary>
    public static StoredQuestionnaire Read(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement) ?? Empty;
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    public static string Write(StoredQuestionnaire stored)
    {
        ArgumentNullException.ThrowIfNull(stored);

        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", Version);
            if (stored.TaxYear is { } taxYear)
            {
                writer.WriteNumber("taxYear", taxYear);
            }

            if (stored.Position is { } position)
            {
                writer.WriteString("position", position);
            }

            writer.WriteStartArray("visited");
            foreach (var card in stored.Visited)
            {
                writer.WriteStringValue(card);
            }

            writer.WriteEndArray();
            writer.WritePropertyName("answers");
            ProfileJson.Write(writer, stored.Answers);
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static StoredQuestionnaire? Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("version", out var version)
            || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out var number)
            || number != Version
            || !root.TryGetProperty("answers", out var answers))
        {
            return null;
        }

        int? taxYear = null;
        if (root.TryGetProperty("taxYear", out var year))
        {
            if (year.ValueKind != JsonValueKind.Number || !year.TryGetInt32(out var value))
            {
                return null;
            }

            taxYear = value;
        }

        string? position = null;
        if (root.TryGetProperty("position", out var place))
        {
            if (place.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            position = place.GetString();
        }

        var visited = new List<string>();
        if (root.TryGetProperty("visited", out var cards))
        {
            if (cards.ValueKind != JsonValueKind.Array || cards.EnumerateArray().Any(card => card.ValueKind != JsonValueKind.String))
            {
                return null;
            }

            visited.AddRange(cards.EnumerateArray().Select(card => card.GetString()!));
        }

        var profile = ProfileJson.Read(answers);
        return profile.Issues.Count == 0 ? new StoredQuestionnaire(taxYear, position, visited, profile.Profile) : null;
    }
}
