namespace TaxBear.Domain.Rules;

/// <summary>
/// Ergebniszeile im Aufbau, bevor <see cref="PersonRule"/>, <see cref="HouseholdRule"/> oder <see cref="ChildRule"/> sie in
/// eine <see cref="ResultLine"/> übersetzt.
/// Offene Antworten und Texte für «Bitte prüfen» lassen sich anhängen; sie wirken nur auf Zeilen, die gelten
/// (Entscheidungsprotokoll vom 2026-12-12, Task 2.3).
/// </summary>
internal sealed record LineDraft(Applicability Status, decimal? Limit = null, decimal? Deductible = null, Calculation? Calculation = null)
{
    public static LineDraft NotApplicable { get; } = new(Applicability.NotApplicable);

    public IReadOnlyList<MessageRef> OpenQuestions { get; init; } = [];

    public IReadOnlyList<OpenAnswer> OpenAnswers { get; init; } = [];

    /// <summary>Texte aus <c>messages</c>, die die Zeile erklären, ohne dass etwas zu prüfen ist (Task 6.4d).</summary>
    public IReadOnlyList<MessageRef> Notes { get; init; } = [];

    /// <summary>Eingetragener Betrag ohne abziehbaren Betrag; er gilt nur, solange die Zeile erfüllt ist und ihn nicht zeigt.</summary>
    public PendingAmount? Pending { get; init; }

    /// <summary>Die Erklärung zum eingetragenen Betrag, wenn die Zeile erfüllt ist und keinen abziehbaren Betrag zeigt.</summary>
    public PendingAmount? ShownPending => Status == Applicability.Likely && Deductible is null ? Pending : null;

    /// <summary>Die Zeile gilt: erfüllt, automatisch oder «Bitte prüfen».</summary>
    public bool Applies => Status is Applicability.Likely or Applicability.Automatic or Applicability.NeedsCheck;

    /// <summary>Erfüllt, mit Höchstbetrag, abziehbarem Betrag und Berechnungsweg, soweit bestimmt.</summary>
    public static LineDraft Likely(decimal? limit, decimal? deductible, Calculation? calculation) =>
        new(Applicability.Likely, limit, deductible, calculation);

    /// <summary>
    /// Automatisch gewährt, wo der Katalog den Abzug als automatisch führt, mit Höchstbetrag, abziehbarem Betrag und
    /// Berechnungsweg, soweit bestimmt.
    /// </summary>
    public static LineDraft Automatic(decimal? limit, decimal? deductible, Calculation? calculation) =>
        new(Applicability.Automatic, limit, deductible, calculation);

    /// <summary>
    /// Eine Bedingung hängt von der Antwort «weiss nicht» in <paramref name="field"/> ab: «Bitte prüfen» mit dieser Antwort.
    /// Den abziehbaren Betrag behält die Zeile nur, wenn er nicht von der Antwort abhängt (K3).
    /// </summary>
    public LineDraft Open(string field, Scope scope, bool keepDeductible = false)
    {
        var answer = new OpenAnswer(field, scope);
        return !Applies ? this : NeedsCheck(keepDeductible) with
        {
            OpenAnswers = OpenAnswers.Contains(answer) ? OpenAnswers : [.. OpenAnswers, answer],
        };
    }

    /// <summary>
    /// «Bitte prüfen» mit dem Text <paramref name="message"/> aus <c>messages</c>. Den abziehbaren Betrag behält die Zeile
    /// nur, wo ein Entscheid ihn festlegt (K3).
    /// </summary>
    public LineDraft Check(string message, bool keepDeductible = false)
    {
        var reference = new MessageRef(message);
        return !Applies ? this : NeedsCheck(keepDeductible) with
        {
            OpenQuestions = OpenQuestions.Contains(reference) ? OpenQuestions : [.. OpenQuestions, reference],
        };
    }

    private LineDraft NeedsCheck(bool keepDeductible) =>
        this with { Status = Applicability.NeedsCheck, Deductible = keepDeductible ? Deductible : null };
}
