using Microsoft.JSInterop;

namespace TaxBear.Web.Client;

/// <summary>
/// Der Titel des Tabs, den der Browser auch als Namen für das PDF vorschlägt (Task 4.2). Ein <c>PageTitle</c> wirkt auf der
/// interaktiven Seite nur beim Prerendering: Der <c>HeadOutlet</c> in App.razor ist statisch, und was die Seite danach im
/// Browser rendert, erreicht ihn nicht. Deshalb setzt der Client <c>document.title</c> über JS-Interop, ohne eigenes Skript
/// (Entscheidungsprotokoll vom 2026-12-14, Task 4.2).
/// </summary>
public sealed class DocumentTitle(IJSRuntime js)
{
    public ValueTask SetAsync(string title) => js.SetValueAsync("document.title", title);
}
