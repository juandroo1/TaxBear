using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.JSInterop;

namespace TaxBear.Web.Client.State;

/// <summary>
/// Zustand des Fragebogens. Er lebt im WebAssembly-Client und wird im sessionStorage des Tabs gespiegelt,
/// damit er einen Reload übersteht und mit dem Tab verschwindet (AK-2.6). Platzhalter bis Phase 3:
/// nur der aktuelle Schritt.
/// </summary>
public sealed class QuestionnaireState(IJSRuntime js)
{
    public const string StorageKey = "taxbear.fragebogen";

    private bool loaded;

    public int Step { get; private set; } = 1;

    public bool CanGoBack => Step > 1;

    /// <summary>Liest den gespiegelten Zustand einmal pro Laufzeit des Clients; danach gilt der Arbeitsspeicher.</summary>
    public async Task LoadAsync()
    {
        if (loaded)
        {
            return;
        }

        var json = await js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
        Step = Parse(json) is { Step: >= 1 } snapshot ? snapshot.Step : 1;
        loaded = true;
    }

    public Task NextAsync()
    {
        Step++;
        return SaveAsync();
    }

    public Task BackAsync()
    {
        if (!CanGoBack)
        {
            return Task.CompletedTask;
        }

        Step--;
        return SaveAsync();
    }

    private async Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(new QuestionnaireSnapshot(Step), ClientJsonContext.Default.QuestionnaireSnapshot);
        await js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, json);
    }

    // Ein beschädigter oder fremder Eintrag führt zum Neustart statt zu einem Fehler.
    private static QuestionnaireSnapshot? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, ClientJsonContext.Default.QuestionnaireSnapshot);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

internal sealed record QuestionnaireSnapshot(int Step);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(QuestionnaireSnapshot))]
internal sealed partial class ClientJsonContext : JsonSerializerContext;
