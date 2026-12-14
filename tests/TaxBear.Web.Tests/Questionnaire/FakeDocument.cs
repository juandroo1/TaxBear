using Microsoft.JSInterop;

using TaxBear.Web.Client;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Das Dokument des Browsers im Test, für <see cref="DocumentTitle"/>: alle Titel, die der Client dem Tab gibt, in ihrer
/// Reihenfolge. Den Titel aus dem Prerendering setzt der Client nicht; er steht hier nicht.
/// </summary>
internal sealed class FakeDocument : IJSRuntime
{
    public List<string> Titles { get; } = [];

    public ValueTask SetValueAsync<TValue>(string identifier, TValue value) => SetValueAsync(identifier, value, CancellationToken.None);

    public ValueTask SetValueAsync<TValue>(string identifier, TValue value, CancellationToken cancellationToken)
    {
        Assert.Equal("document.title", identifier);
        Titles.Add(Assert.IsType<string>(value));
        return ValueTask.CompletedTask;
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        throw new InvalidOperationException($"Unerwarteter Aufruf: {identifier}");
}
