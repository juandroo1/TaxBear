using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Zuwendungen;

/// <summary>
/// Mitgliederbeiträge und Zuwendungen an politische Parteien (abzuege.md, Abschnitt E; Entscheidungsprotokoll vom
/// 2026-12-13, Task 2.8): beim Kanton bis zum Höchstbetrag je Person, eine Zeile je Person; beim Bund bis zum Höchstbetrag
/// je Steuererklärung, eine Zeile für den Haushalt mit den Beiträgen aller Personen zusammen.
/// </summary>
internal sealed class ParteibeitraegeRule : IDeductionRule
{
    private const string Maximum = "parteibeitraege.max";

    public string Id => "parteibeitraege";

    public IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.party_contributions",
        "person.party_contributions_amount",
    ];

    public IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Maximum),
        new(JurisdictionId.Ch, Maximum),
    ];

    public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.Offer(Id) is not { } offer)
        {
            return new RuleEvaluation(Id, [], []);
        }

        var lines = new List<ResultLine>();
        foreach (var jurisdiction in parameters.Jurisdictions)
        {
            if (!offer.Jurisdictions.TryGetValue(jurisdiction, out var offered))
            {
                lines.Add(RuleLines.NotOffered(jurisdiction, parameters));
                continue;
            }

            foreach (var taxKind in offered.TaxKinds)
            {
                if (jurisdiction == JurisdictionId.Be)
                {
                    for (var index = 0; index < profile.Persons.Count; index++)
                    {
                        var person = new PersonContext(profile, profile.Persons[index], Scope.Person(index + 1), jurisdiction, parameters);
                        lines.Add(person.ToLine(Person(person), taxKind));
                    }
                }
                else
                {
                    var household = new HouseholdContext(profile, jurisdiction, taxKind, parameters);
                    lines.Add(household.ToLine(Household(household)));
                }
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }

    /// <summary>Kanton: die Beiträge einer Person bis zum Höchstbetrag je Person (StG Art. 38 Abs. 1 Bst. m).</summary>
    private static LineDraft Person(PersonContext context)
    {
        var maximum = context.Number(Maximum);
        var person = context.Person;
        switch (Conditions.Holds(person.PartyContributions))
        {
            case false:
                return LineDraft.NotApplicable;
            case null:
                return LineDraft.Likely(maximum, null, null).Open("person.party_contributions", context.Scope);
        }

        var amount = person.PartyContributionsAmount;
        return amount.State switch
        {
            AnswerState.Unknown => LineDraft.Likely(maximum, null, null).Open("person.party_contributions_amount", context.Scope),
            AnswerState.NotAsked => LineDraft.Likely(maximum, null, null),
            _ when amount.Value <= 0 => LineDraft.NotApplicable,
            _ => LineDraft.Likely(maximum, maximum is { } cap ? Math.Min(amount.Value, cap) : null, null),
        };
    }

    /// <summary>Bund: die Beiträge aller Personen zusammen bis zum Höchstbetrag je Steuererklärung (DBG Art. 33 Abs. 1 Bst. i).</summary>
    private static LineDraft Household(HouseholdContext household)
    {
        var maximum = household.Number(Maximum);
        var open = new List<(string Field, Scope Scope)>();
        var applies = false;
        decimal? total = 0;
        var persons = household.Profile.Persons;
        for (var index = 0; index < persons.Count; index++)
        {
            var person = persons[index];
            var scope = Scope.Person(index + 1);
            switch (Conditions.Holds(person.PartyContributions))
            {
                case false:
                    continue;
                case null:
                    open.Add(("person.party_contributions", scope));
                    applies = true;
                    total = null;
                    continue;
            }

            var amount = person.PartyContributionsAmount;
            switch (amount.State)
            {
                case AnswerState.Unknown:
                    open.Add(("person.party_contributions_amount", scope));
                    applies = true;
                    total = null;
                    break;
                case AnswerState.NotAsked:
                    applies = true;
                    total = null;
                    break;
                default:
                    applies |= amount.Value > 0;
                    total += Math.Max(amount.Value, 0);
                    break;
            }
        }

        if (!applies)
        {
            return LineDraft.NotApplicable;
        }

        var deductible = total is { } sum && maximum is { } cap ? Math.Min(sum, cap) : (decimal?)null;
        return open.Aggregate(LineDraft.Likely(maximum, deductible, null), (draft, answer) => draft.Open(answer.Field, answer.Scope));
    }
}
