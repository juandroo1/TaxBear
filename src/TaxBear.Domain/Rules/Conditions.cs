using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Antworten als Bedingungen, in dreiwertiger Logik (Entscheidungsprotokoll vom 2026-12-11): «nicht gefragt» ergibt «nicht
/// erfüllt», «weiss nicht» ergibt «unklar» (<c>null</c>).
/// </summary>
internal static class Conditions
{
    /// <summary>Ja oder «weiss nicht»: Die Antwort schliesst den üblichen Fall nicht aus.</summary>
    public static bool YesOrUnknown(Answer<bool> answer) => answer.IsUnknown || answer.ValueOrNull == true;

    /// <summary>
    /// Mitarbeit im Beruf, Geschäft oder Betrieb des Ehegatten: Ohne Lohn mit Abrechnung bei den Sozialversicherungen zeigt
    /// die Zeile «Bitte prüfen» mit dem Text <paramref name="message"/> des Abzugs, weil TaxBear nicht weiss, ob die
    /// Erwerbstätigkeit diese Mitarbeit meint oder eine andere. «weiss nicht» bleibt als offene Antwort.
    /// </summary>
    public static LineDraft SpouseBusiness(PersonContext context, LineDraft draft, string message)
    {
        var person = context.Person;
        if (person.SpouseBusiness.IsUnknown)
        {
            return draft.Open("person.spouse_business", context.Scope);
        }

        if (person.SpouseBusiness.ValueOrNull != true)
        {
            return draft;
        }

        return person.SpouseBusinessWage switch
        {
            { IsUnknown: true } => draft.Open("person.spouse_business_wage", context.Scope),
            var wage when wage.ValueOrNull == true => draft,
            _ => draft.Check(message),
        };
    }
}
