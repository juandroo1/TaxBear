using System.Text.Json;

using Microsoft.JSInterop;

using TaxBear.Domain.Answers;

namespace TaxBear.Web.Client.State;

/// <summary>
/// Zustand des Fragebogens (Entscheidungsprotokoll vom 2026-12-14, Tasks 3.2 und 3.3): Steuerjahr, aktuelle Stelle,
/// besuchte Schritte (Spec 002, US-4), die Antworten und die schon geschickten Nachrichten für die Nutzungszahlen (Entscheidungsprotokoll
/// vom 2026-12-15, Task 5.3). Er lebt im WebAssembly-Client und wird im sessionStorage des Tabs gespiegelt, damit
/// er einen Reload übersteht und mit dem Tab verschwindet; mit Zustimmung auch im localStorage, damit er das Schliessen
/// übersteht (AK-2.6). Gelesen wird einmal je Laufzeit des Clients; danach gilt der Arbeitsspeicher. Antworten auf
/// ausgeblendete Fragen bleiben erhalten; die Regeln bekommen nur die sichtbaren. Erlaubt der Browser keinen Speicher,
/// läuft der Fragebogen nur im Arbeitsspeicher.
/// </summary>
public sealed class QuestionnaireState(IJSRuntime js)
{
    public const string StorageKey = "taxbear.fragebogen";

    private const string TabStorage = "sessionStorage";
    private const string DeviceStorage = "localStorage";

    private readonly HashSet<string> visited = new(StringComparer.Ordinal);
    private readonly HashSet<string> reported = new(StringComparer.Ordinal);
    private bool loaded;

    /// <summary>Das gewählte Steuerjahr; <c>null</c>, solange die Person keines gewählt hat.</summary>
    public int? TaxYear { get; private set; }

    /// <summary>Die aktuelle Stelle im Fragebogen, z. B. <c>erwerb@person:1#nettolohn</c>; <c>null</c> am Anfang.</summary>
    public string? Position { get; private set; }

    /// <summary>
    /// Schritte, die die Person mit «Weiter» verlassen hat, z. B. <c>haushalt@household#zivilstand</c>. Stände von vor
    /// Spec 002, US-4, nennen hier Karten, z. B. <c>haushalt@household</c>.
    /// </summary>
    public IReadOnlySet<string> Visited => visited;

    /// <summary>Die Nachrichten für die Nutzungszahlen, die der Client für diesen Fragebogen schon geschickt hat.</summary>
    public IReadOnlySet<string> Reported => reported;

    /// <summary>Alle Antworten, auch auf Fragen, die zurzeit ausgeblendet sind; immer mit mindestens einer Person.</summary>
    public TaxpayerProfile Answers { get; private set; } = StoredQuestionnaire.EmptyAnswers;

    /// <summary>
    /// Die Person will den Fortschritt auf diesem Gerät speichern: Es gibt einen Eintrag im localStorage
    /// (Entscheidungsprotokoll vom 2026-12-14, Task 3.3).
    /// </summary>
    public bool SaveOnDevice { get; private set; }

    /// <summary>Der Browser erlaubt den sessionStorage und den localStorage; sonst gilt nur der Arbeitsspeicher.</summary>
    public bool StorageAvailable { get; private set; } = true;

    /// <summary>
    /// Liest den Zustand einmal je Laufzeit des Clients: aus dem sessionStorage des Tabs, ohne gültigen Eintrag dort aus dem
    /// localStorage. Danach gilt der Arbeitsspeicher.
    /// </summary>
    public async Task LoadAsync()
    {
        if (loaded)
        {
            return;
        }

        try
        {
            var stored = StoredQuestionnaire.Read(await js.InvokeAsync<string?>($"{TabStorage}.getItem", StorageKey));
            var device = await js.InvokeAsync<string?>($"{DeviceStorage}.getItem", StorageKey);
            SaveOnDevice = device is not null;
            var fromDevice = ReferenceEquals(stored, StoredQuestionnaire.Empty) && device is not null;
            Apply(fromDevice ? StoredQuestionnaire.Read(device) : stored);
            if (fromDevice)
            {
                // Ein neuer Tab übernimmt den Stand vom Gerät in seinen sessionStorage: So übersteht er einen Reload auch,
                // wenn die Person das Kreuz wegnimmt, bevor sie etwas ändert.
                await js.InvokeVoidAsync($"{TabStorage}.setItem", StorageKey, Json());
            }
        }
        catch (JSException)
        {
            Unavailable();
        }

        loaded = true;
    }

    public void SetTaxYear(int? taxYear) => TaxYear = taxYear;

    public void SetPosition(string? position) => Position = position;

    public void SetAnswers(TaxpayerProfile answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        Answers = answers;
    }

    public void MarkVisited(string key) => visited.Add(key);

    /// <summary>
    /// Merkt sich eine Nachricht für die Nutzungszahlen, bevor der Client sie schickt; <c>false</c>, wenn er sie für diesen
    /// Fragebogen schon geschickt hat.
    /// </summary>
    public bool MarkReported(string usageEvent) => reported.Add(usageEvent);

    /// <summary>
    /// Spiegelt den Zustand in den sessionStorage und, wenn die Person es will, in den localStorage. Hat ein anderer Tab
    /// den Eintrag im localStorage gelöscht, gilt das auch hier: Der Client schreibt ihn nicht neu.
    /// </summary>
    public async Task SaveAsync()
    {
        if (!StorageAvailable)
        {
            return;
        }

        var json = Json();
        try
        {
            await js.InvokeVoidAsync($"{TabStorage}.setItem", StorageKey, json);
            if (!SaveOnDevice)
            {
                return;
            }

            if (await js.InvokeAsync<string?>($"{DeviceStorage}.getItem", StorageKey) is null)
            {
                SaveOnDevice = false;
                return;
            }

            await js.InvokeVoidAsync($"{DeviceStorage}.setItem", StorageKey, json);
        }
        catch (JSException)
        {
            Unavailable();
        }
    }

    /// <summary>Kästchen «Fortschritt auf diesem Gerät speichern»: angekreuzt in den localStorage schreiben, sonst dort löschen.</summary>
    public async Task SetSaveOnDeviceAsync(bool save)
    {
        if (!StorageAvailable)
        {
            return;
        }

        SaveOnDevice = save;
        try
        {
            if (save)
            {
                await js.InvokeVoidAsync($"{DeviceStorage}.setItem", StorageKey, Json());
            }
            else
            {
                await js.InvokeVoidAsync($"{DeviceStorage}.removeItem", StorageKey);
            }
        }
        catch (JSException)
        {
            Unavailable();
        }
    }

    /// <summary>
    /// «Daten löschen»: leert den Arbeitsspeicher, den sessionStorage und den localStorage; das Kreuz fällt weg. Beide
    /// Speicher versucht der Client auch dann, wenn einer scheitert oder der Browser vorher keinen Speicher erlaubte.
    /// </summary>
    public async Task ClearAsync()
    {
        Apply(StoredQuestionnaire.Empty);
        SaveOnDevice = false;
        foreach (var storage in (string[])[TabStorage, DeviceStorage])
        {
            try
            {
                await js.InvokeVoidAsync($"{storage}.removeItem", StorageKey);
            }
            catch (JSException)
            {
                StorageAvailable = false;
            }
        }
    }

    private string Json() =>
        StoredQuestionnaire.Write(new StoredQuestionnaire(TaxYear, Position, [.. visited.Order(StringComparer.Ordinal)], Answers)
        {
            Reported = [.. reported.Order(StringComparer.Ordinal)],
        });

    private void Apply(StoredQuestionnaire stored)
    {
        TaxYear = stored.TaxYear;
        Position = stored.Position;
        Answers = stored.Answers;
        visited.Clear();
        visited.UnionWith(stored.Visited);
        reported.Clear();
        reported.UnionWith(stored.Reported);
    }

    private void Unavailable()
    {
        StorageAvailable = false;
        SaveOnDevice = false;
    }
}

/// <summary>
/// Der Zustand im sessionStorage und im localStorage, Format Version 1:
/// <c>{"version":1,"taxYear":2026,"position":"…","visited":[…],"reported":[…],"answers":{…}}</c>, die Antworten im
/// Format der Fallbeispiele (<see cref="ProfileJson"/>). <c>reported</c> fehlt, solange der Client keine Nachricht für die
/// Nutzungszahlen geschickt hat (Task 5.3). Ein beschädigter Eintrag oder eine andere Version heisst Neustart.
/// </summary>
public sealed record StoredQuestionnaire(int? TaxYear, string? Position, IReadOnlyList<string> Visited, TaxpayerProfile Answers)
{
    public const int Version = 1;

    /// <summary>
    /// Die Nachrichten für die Nutzungszahlen, die der Client für diesen Fragebogen schon geschickt hat, z. B.
    /// <c>started</c> (Entscheidungsprotokoll vom 2026-12-15, Task 5.3).
    /// </summary>
    public IReadOnlyList<string> Reported { get; init; } = [];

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
            if (stored.Reported.Count > 0)
            {
                writer.WriteStartArray("reported");
                foreach (var usageEvent in stored.Reported)
                {
                    writer.WriteStringValue(usageEvent);
                }

                writer.WriteEndArray();
            }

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

        var reported = new List<string>();
        if (root.TryGetProperty("reported", out var events))
        {
            if (events.ValueKind != JsonValueKind.Array || events.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
            {
                return null;
            }

            reported.AddRange(events.EnumerateArray().Select(item => item.GetString()!));
        }

        var profile = ProfileJson.Read(answers);
        return profile.Issues.Count == 0
            ? new StoredQuestionnaire(taxYear, position, visited, profile.Profile) { Reported = reported }
            : null;
    }
}
