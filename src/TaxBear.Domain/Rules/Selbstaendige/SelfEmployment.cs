using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules.Selbstaendige;

/// <summary>
/// Selbständige Erwerbstätigkeit einer Person, für den Hinweis zu den Sozialversicherungsbeiträgen und die Checkliste
/// Geschäftsaufwand (abzuege.md, Abschnitt L; Entscheidungsprotokoll vom 2026-12-13, Task 2.10). Je Angabe ja, nein oder
/// unklar; «nicht gefragt» ist nein, wie bei allen Regeln.
/// </summary>
/// <param name="Active">Selbständig im Haupt- oder Nebenerwerb.</param>
/// <param name="Partnership">Beteiligt an einer Personengesellschaft statt an einem Einzelunternehmen.</param>
/// <param name="Agriculture">Selbständig in der Land- oder Forstwirtschaft.</param>
internal readonly record struct SelfEmployment(bool? Active, bool? Partnership, bool? Agriculture)
{
    private const Employment SelfEmployed = Employment.SelfEmployedMain | Employment.SelfEmployedSide;

    /// <summary>Die Eingaben der beiden Regeln.</summary>
    public static IReadOnlyCollection<string> Fields { get; } =
        ["household.persons", "person.employment", "person.self_employment_form", "person.agriculture"];

    public static SelfEmployment Of(PersonAnswers person) => new(
        Conditions.Includes(person.Employment, SelfEmployed),
        Conditions.Is(person.SelfEmploymentForm, SelfEmploymentForm.Partnership),
        Conditions.Holds(person.Agriculture));

    /// <summary>Selbständig mit einem Einzelunternehmen ausserhalb der Land- und Forstwirtschaft (Formular 9)?</summary>
    public bool? SoleProprietorship => Conditions.And(Active, Conditions.And(!Partnership, !Agriculture));

    /// <summary>Hängt die Antworten «weiss nicht» an: Erwerbssituation, Form der Tätigkeit, Land- und Forstwirtschaft.</summary>
    public LineDraft OpenAnswers(LineDraft draft, Scope scope)
    {
        if (Active is null)
        {
            draft = draft.Open("person.employment", scope);
        }

        if (Partnership is null)
        {
            draft = draft.Open("person.self_employment_form", scope);
        }

        return Agriculture is null ? draft.Open("person.agriculture", scope) : draft;
    }
}
