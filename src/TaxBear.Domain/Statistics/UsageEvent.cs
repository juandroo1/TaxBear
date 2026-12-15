using System.Text.Json.Serialization;

namespace TaxBear.Domain.Statistics;

/// <summary>
/// Eine Nachricht für die anonymen Nutzungszahlen (AK-8.3; Entscheidungsprotokoll vom 2026-12-15, Task 5.3): nur das
/// Ereignis, ohne Steuerjahr, Antworten oder ID. Weitere Felder lehnt der Server ab, damit auch ein veränderter Client
/// nichts mitschicken kann.
/// </summary>
/// <param name="Event"><see cref="UsageEvents.Started"/> oder <see cref="UsageEvents.Completed"/>.</param>
public sealed record UsageEvent(string Event);

/// <summary>Die Ereignisse, wie sie über die API gehen.</summary>
public static class UsageEvents
{
    /// <summary>Die Person hat die erste Karte eines Fragebogens mit «Weiter» verlassen.</summary>
    public const string Started = "started";

    /// <summary>Die Person hat die Auswertung oder «Hier endet der Fragebogen» erreicht.</summary>
    public const string Completed = "completed";

    /// <summary>Ist der Text eines der beiden Ereignisse, genau so geschrieben?</summary>
    public static bool IsKnown(string value) => value is Started or Completed;
}

/// <summary>
/// JSON der Nachricht ohne Reflection, damit Trimming im Client nichts bricht. Streng: <c>event</c> muss vorkommen und darf
/// nicht <c>null</c> sein, und unbekannte oder doppelte Felder machen die Nachricht ungültig.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false)]
[JsonSerializable(typeof(UsageEvent))]
public sealed partial class UsageEventJsonContext : JsonSerializerContext;
