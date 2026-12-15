using System.Text.Json.Serialization;

namespace TaxBear.Domain.Feedback;

/// <summary>
/// Eine Meldung aus der Auswertung (AK-5.1; Entscheidungsprotokoll vom 2026-12-15, Task 5.2): genau Text, Art, Abzug und
/// Steuerjahr. Den Zeitpunkt setzt der Server; weitere Felder lehnt er ab, damit auch ein veränderter Client keine
/// Antworten mitschicken kann.
/// </summary>
/// <param name="Year">Steuerjahr der Auswertung.</param>
/// <param name="Kind"><see cref="FeedbackKinds.Wrong"/> für «Fehler melden», <see cref="FeedbackKinds.Missing"/> für «Abzug fehlt».</param>
/// <param name="RuleId">ID des Abzugs im Katalog; bei «Abzug fehlt» leer.</param>
/// <param name="Message">Der Text der Person.</param>
public sealed record FeedbackSubmission(int Year, string Kind, string? RuleId, string Message)
{
    /// <summary>Höchstens so viele Zeichen (AK-5.1), gezählt wie <c>maxlength</c> im Browser (UTF-16).</summary>
    public const int MessageMaxLength = 1000;
}

/// <summary>Die Arten einer Meldung, wie sie über die API gehen und in der Datenbank stehen.</summary>
public static class FeedbackKinds
{
    /// <summary>«Fehler melden» bei einem Abzug oder Tipp.</summary>
    public const string Wrong = "wrong";

    /// <summary>«Abzug fehlt» am Ende der Auswertung.</summary>
    public const string Missing = "missing";
}

/// <summary>
/// JSON der Meldung ohne Reflection, damit Trimming im Client nichts bricht. Streng: Jedes Feld muss vorkommen, nur
/// <c>ruleId</c> darf <c>null</c> sein, und unbekannte oder doppelte Felder machen die Meldung ungültig.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false)]
[JsonSerializable(typeof(FeedbackSubmission))]
public sealed partial class FeedbackJsonContext : JsonSerializerContext;
