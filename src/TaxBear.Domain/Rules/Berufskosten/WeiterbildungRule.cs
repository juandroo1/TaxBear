using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Berufsorientierte Aus- und Weiterbildung (abzuege.md, Abschnitt A; Entscheidungsprotokoll vom 2026-12-12, Task 2.3):
/// die selbst getragenen Kosten bis zum Höchstbetrag, auch ohne Erwerbstätigkeit. Es braucht einen ersten Abschluss auf
/// Sekundarstufe II oder das Mindestalter, vollendet vor dem Steuerjahr (StG Art. 38 Abs. 1 Bst. n; DBG Art. 33 Abs. 1
/// Bst. j).
/// </summary>
internal sealed class WeiterbildungRule : PersonRule
{
    private const string Max = "weiterbildung.max";
    private const string MinimumAge = "weiterbildung.mindestalter";

    public override string Id => "weiterbildung";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.birth_year",
        "person.further_education",
        "person.further_education_amount",
        "person.upper_secondary_degree",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Max),
        new(JurisdictionId.Be, MinimumAge),
        new(JurisdictionId.Ch, Max),
        new(JurisdictionId.Ch, MinimumAge),
    ];

    protected override LineDraft Evaluate(PersonContext person)
    {
        var answers = person.Person;
        if (!ProfessionalCosts.YesOrUnknown(answers.FurtherEducation))
        {
            return LineDraft.NotApplicable;
        }

        var max = person.Number(Max);
        var amount = answers.FurtherEducationAmount.ValueOrNull;
        var draft = LineDraft.Likely(max, amount is { } costs && max is { } cap ? Math.Min(costs, cap) : null, null);
        if (answers.FurtherEducation.IsUnknown)
        {
            draft = draft.Open("person.further_education", person.Scope);
        }

        if (answers.UpperSecondaryDegree.ValueOrNull == true)
        {
            return draft;
        }

        var age = AgeCondition(person);
        if (answers.UpperSecondaryDegree.IsUnknown)
        {
            // Mit Abschluss gilt der Abzug, ohne entscheidet das Alter: offen, ausser das Alter genügt schon.
            if (age == Age.Reached)
            {
                return draft;
            }

            draft = draft.Open("person.upper_secondary_degree", person.Scope);
            return age == Age.Unknown ? draft.Open("person.birth_year", person.Scope) : draft;
        }

        return age switch
        {
            Age.Reached => draft,
            Age.ReachedInTaxYear => draft.Check("bitte_pruefen_mindestalter"),
            Age.Unknown => draft.Open("person.birth_year", person.Scope),
            _ => LineDraft.NotApplicable,
        };
    }

    /// <summary>
    /// Kanton: Haben beide Ehegatten Kosten, zeigt TaxBear den Höchstbetrag je Person mit «Bitte prüfen», mit den Beträgen
    /// (Frage 2).
    /// </summary>
    protected override IReadOnlyList<LineDraft> Adjust(IReadOnlyList<PersonContext> persons, IReadOnlyList<LineDraft> drafts)
    {
        var both = persons.Count == 2
            && persons[0].IsCanton
            && persons.All(person => person.Person.FurtherEducation.ValueOrNull == true)
            && drafts.All(draft => draft.Applies);

        return both ? [.. drafts.Select(draft => draft.Check("bitte_pruefen_beide_ehegatten", keepDeductible: true))] : drafts;
    }

    /// <summary>
    /// Mindestalter: vollendet, wenn die Person es vor dem Steuerjahr erreicht hat; im Steuerjahr selbst zählen nur Kosten ab
    /// dem Geburtstag («Bitte prüfen»). Ohne Wert des Parameters gilt die Bedingung als nicht erfüllt.
    /// </summary>
    private static Age AgeCondition(PersonContext person)
    {
        var age = person.Person.AgeIn(person.TaxYear);
        if (person.Number(MinimumAge) is not { } minimum)
        {
            return Age.NotReached;
        }

        return age.State switch
        {
            AnswerState.Unknown => Age.Unknown,
            AnswerState.Answered when age.Value > minimum => Age.Reached,
            AnswerState.Answered when age.Value == minimum => Age.ReachedInTaxYear,
            _ => Age.NotReached,
        };
    }

    private enum Age
    {
        NotReached,
        ReachedInTaxYear,
        Reached,
        Unknown,
    }
}
