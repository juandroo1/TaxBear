using TaxBear.Data;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Feedback;

namespace TaxBear.Web.Feedback;

/// <summary>Ergebnis der Prüfung: die Fehler je Feld oder die Werte, die gespeichert werden.</summary>
internal sealed record FeedbackCheck(IDictionary<string, string[]> Errors, FeedbackKind Kind, string? RuleId, string Message);

/// <summary>
/// Prüft eine Meldung (Entscheidungsprotokoll vom 2026-12-15, Task 5.2): Steuerjahr angeboten, Art bekannt, Abzug im
/// ausgelieferten Katalog des Jahres (nur bei «Fehler melden»), Text nicht leer, höchstens 1'000 Zeichen und ohne
/// Steuerzeichen ausser Zeilenumbruch und Tabulator.
/// </summary>
internal static class FeedbackValidation
{
    public const string YearError = "Für dieses Steuerjahr gibt es keinen Katalog.";
    public const string KindError = "Die Art muss wrong oder missing sein.";
    public const string RuleMissingError = "«Fehler melden» braucht den Abzug.";
    public const string RuleUnknownError = "Diesen Abzug gibt es im Katalog des Steuerjahrs nicht.";
    public const string RuleNotExpectedError = "«Abzug fehlt» nennt keinen Abzug.";
    public const string MessageEmptyError = "Der Text fehlt.";
    public const string MessageTooLongError = "Der Text hat mehr als 1'000 Zeichen.";
    public const string MessageControlError = "Der Text enthält Steuerzeichen.";

    /// <param name="catalogs">Die Kataloge, wie die API sie ausliefert; öffentlich nur verifizierte Abzüge.</param>
    public static FeedbackCheck Check(FeedbackSubmission submission, IReadOnlyList<TaxYearCatalog> catalogs)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var catalog = catalogs.FirstOrDefault(candidate => candidate.TaxYear == submission.Year);
        if (catalog is null)
        {
            errors["year"] = [YearError];
        }

        FeedbackKind? kind = submission.Kind switch
        {
            FeedbackKinds.Wrong => FeedbackKind.Wrong,
            FeedbackKinds.Missing => FeedbackKind.Missing,
            _ => null,
        };
        switch (kind)
        {
            case null:
                errors["kind"] = [KindError];
                break;
            case FeedbackKind.Wrong when string.IsNullOrEmpty(submission.RuleId):
                errors["ruleId"] = [RuleMissingError];
                break;
            case FeedbackKind.Wrong when catalog is not null && catalog.Deductions.All(deduction => deduction.Id != submission.RuleId):
                errors["ruleId"] = [RuleUnknownError];
                break;
            case FeedbackKind.Missing when submission.RuleId is not null:
                errors["ruleId"] = [RuleNotExpectedError];
                break;
        }

        var message = Normalize(submission.Message);
        if (message.Length == 0)
        {
            errors["message"] = [MessageEmptyError];
        }
        else if (message.Length > FeedbackSubmission.MessageMaxLength)
        {
            errors["message"] = [MessageTooLongError];
        }
        else if (message.Any(character => char.IsControl(character) && character is not '\n' and not '\t'))
        {
            errors["message"] = [MessageControlError];
        }

        return new FeedbackCheck(errors, kind ?? FeedbackKind.Other, submission.RuleId, message);
    }

    /// <summary>Zeilenumbrüche als LF, wie im Textfeld des Browsers, ohne Leerzeichen am Rand.</summary>
    internal static string Normalize(string message) => message.ReplaceLineEndings("\n").Trim();
}
