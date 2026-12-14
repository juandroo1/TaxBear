using Microsoft.JSInterop;

using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// sessionStorage und localStorage des Browsers im Test, für <see cref="QuestionnaireState"/>: je ein Wörterbuch, dazu
/// alle Aufrufe in ihrer Reihenfolge. Was ein anderer Tab tut, ändert der Test direkt in <see cref="Device"/>. Ein
/// blockierter Speicher wirft wie im Browser eine <see cref="JSException"/>.
/// </summary>
internal sealed class FakeBrowserStorage : IJSRuntime
{
    public const string Session = "sessionStorage";
    public const string Local = "localStorage";

    /// <summary>Der sessionStorage des Tabs.</summary>
    public Dictionary<string, string> Tab { get; } = new(StringComparer.Ordinal);

    /// <summary>Der localStorage, den alle Tabs teilen.</summary>
    public Dictionary<string, string> Device { get; } = new(StringComparer.Ordinal);

    public List<StorageCall> Calls { get; } = [];

    /// <summary>Der Browser erlaubt keinen Speicher, z. B. weil alle Website-Daten blockiert sind.</summary>
    public bool Blocked { get; set; }

    /// <summary>Legt den Zustand des Fragebogens in einen der Speicher; <c>null</c> heisst ohne Eintrag.</summary>
    public static void Put(Dictionary<string, string> storage, string? json)
    {
        if (json is null)
        {
            storage.Remove(QuestionnaireState.StorageKey);
        }
        else
        {
            storage[QuestionnaireState.StorageKey] = json;
        }
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        var arguments = args ?? [];
        Calls.Add(new StorageCall(identifier, arguments));
        if (Blocked)
        {
            return ValueTask.FromException<TValue>(new JSException("SecurityError: Access is denied for this document."));
        }

        var separator = identifier.IndexOf('.', StringComparison.Ordinal);
        var storage = identifier[..separator] switch
        {
            Session => Tab,
            Local => Device,
            _ => throw new InvalidOperationException($"Unerwarteter Aufruf: {identifier}"),
        };
        var key = Assert.IsType<string>(arguments[0]);
        switch (identifier[(separator + 1)..])
        {
            case "getItem":
                return ValueTask.FromResult((TValue)(object?)storage.GetValueOrDefault(key)!);
            case "setItem":
                storage[key] = Assert.IsType<string>(arguments[1]);
                return ValueTask.FromResult(default(TValue)!);
            case "removeItem":
                storage.Remove(key);
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new InvalidOperationException($"Unerwarteter Aufruf: {identifier}");
        }
    }
}

internal sealed record StorageCall(string Identifier, object?[] Arguments);
