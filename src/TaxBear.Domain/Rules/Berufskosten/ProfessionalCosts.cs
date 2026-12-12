using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Was die Berufskosten gemeinsam haben (abzuege.md, Abschnitt A, «Gemeinsam für alle Berufskosten»; Entscheidungsprotokoll
/// vom 2026-12-12, Task 2.3).
/// </summary>
internal static class ProfessionalCosts
{
    /// <summary>Text für «Bitte prüfen» bei Mitarbeit im Geschäft des Ehegatten ohne Lohn.</summary>
    public const string SpouseBusinessMessage = "bitte_pruefen_mitarbeit_ehegatte";

    /// <summary>
    /// Die Berufskosten gelten nur bei unselbständigem Erwerb der Art <paramref name="employment"/> (BKV Art. 1 Abs. 1;
    /// EFD-VO Art. 1 Abs. 1). Bei Mitarbeit im Beruf, Geschäft oder Gewerbe des Ehegatten braucht es einen Lohn mit
    /// Abrechnung bei den Sozialversicherungen (BKV Art. 4; EFD-VO Art. 2); fehlt er, zeigt die Zeile «Bitte prüfen», weil
    /// TaxBear nicht weiss, ob die Anstellung diese Mitarbeit meint oder eine andere Stelle.
    /// </summary>
    public static LineDraft Employed(PersonContext context, Employment employment, Func<LineDraft> evaluate)
    {
        var person = context.Person;
        var answer = person.Employment;
        if (answer.IsNotAsked || (answer.IsAnswered && (answer.Value & employment) == 0))
        {
            return LineDraft.NotApplicable;
        }

        var draft = evaluate();
        if (answer.IsUnknown)
        {
            draft = draft.Open("person.employment", context.Scope);
        }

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
            _ => draft.Check(SpouseBusinessMessage),
        };
    }

    /// <summary>
    /// Arbeitstage am Arbeitsort: die Arbeitstage ohne die Homeoffice-Tage (Entscheidungsprotokoll vom 2026-12-12);
    /// <c>null</c>, wenn eine Angabe fehlt oder mehr Homeoffice-Tage als Arbeitstage angegeben sind.
    /// </summary>
    public static decimal? DaysAtWork(PersonAnswers person)
    {
        decimal? homeOffice = person.HomeOfficeDays.State switch
        {
            AnswerState.NotAsked => 0,
            AnswerState.Answered => person.HomeOfficeDays.Value,
            _ => null,
        };

        return person.Workdays.ValueOrNull - homeOffice is { } days && days >= 0 ? days : null;
    }

    /// <summary>Ja oder «weiss nicht»: Die Antwort schliesst den üblichen Fall nicht aus.</summary>
    public static bool YesOrUnknown(Answer<bool> answer) => answer.IsUnknown || answer.ValueOrNull == true;

    /// <summary>Prozentsatz eines Betrags, mindestens <paramref name="minimum"/>, höchstens <paramref name="maximum"/> und nicht mehr als der Betrag.</summary>
    public static decimal FlatRate(decimal amount, decimal percent, decimal minimum, decimal maximum) =>
        Math.Min(Math.Min(Math.Max(amount * percent / 100, minimum), maximum), amount);
}
