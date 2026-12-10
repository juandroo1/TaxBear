namespace TaxBear.Data;

/// <summary>Eine Rückmeldung aus dem Feedback-Formular (AK-5.1). Enthält keine Antworten aus dem Fragebogen.</summary>
public sealed class Feedback
{
    public const int MessageMaxLength = 1000;
    public const int RuleIdMaxLength = 100;

    public Guid Id { get; set; }

    /// <summary>Zeitpunkt der Meldung, immer in UTC (Offset 0).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Steuerjahr des Katalogs, zu dem die Meldung gehört.</summary>
    public int Year { get; set; }

    /// <summary>Betroffene Regel; leer bei «Abzug fehlt» oder allgemeinen Meldungen.</summary>
    public string? RuleId { get; set; }

    public FeedbackKind Kind { get; set; }

    public required string Message { get; set; }

    public FeedbackStatus Status { get; set; }
}

public enum FeedbackKind
{
    Wrong,
    Missing,
    Other,
}

public enum FeedbackStatus
{
    New,
    Done,
}
