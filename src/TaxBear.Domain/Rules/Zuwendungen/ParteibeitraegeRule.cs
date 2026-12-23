using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Zuwendungen;

/// <summary>
/// Mitgliederbeiträge und Zuwendungen an politische Parteien (abzuege.md, Abschnitt E; Entscheidungsprotokoll vom
/// 2026-12-13, Task 2.8): beim Kanton bis zum Höchstbetrag je Person, eine Zeile je Person; beim Bund bis zum Höchstbetrag
/// je Steuererklärung, eine Zeile für den Haushalt mit den Beiträgen aller Personen zusammen. Führt der Katalog die Meldung
/// <c>bitte_pruefen_hoechstbetrag_ehepaar</c>, weil keine Quelle des Jahres diesen Bezug nennt, weisen die Zeilen eines
/// Ehepaars darauf hin, wenn beide zusammen über dem Höchstbetrag liegen (Entscheidungsprotokoll vom 2026-12-23, Task 2.12).
/// </summary>
internal sealed class ParteibeitraegeRule : IDeductionRule
{
    private const string Maximum = "parteibeitraege.max";
    private const string CoupleMessage = "bitte_pruefen_hoechstbetrag_ehepaar";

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
                        lines.Add(person.ToLine(Couple(Person(person), profile, offer, person.Number(Maximum)), taxKind));
                    }
                }
                else
                {
                    var household = new HouseholdContext(profile, jurisdiction, taxKind, parameters);
                    lines.Add(household.ToLine(Couple(Household(household), profile, offer, household.Number(Maximum))));
                }
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }

    /// <summary>Hinweis, wenn es einen Unterschied macht, ob der Höchstbetrag je Person oder je Steuererklärung gilt.</summary>
    private static LineDraft Couple(LineDraft draft, TaxpayerProfile profile, DeductionOffer offer, decimal? maximum) =>
        maximum is { } cap
        && offer.Messages.Contains(CoupleMessage)
        && profile.Persons
            .Where(person => person.PartyContributions.ValueOrNull == true)
            .Sum(person => Math.Clamp(person.PartyContributionsAmount.ValueOrNull ?? 0, 0, cap)) > cap
            ? draft.Advise(CoupleMessage)
            : draft;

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

        // Ein Betrag «weiss nicht» bestimmt nur den Betrag und gilt wie ein fehlender Betrag (Entscheidungsprotokoll vom
        // 2026-12-12, Task 2.3, und vom 2026-12-13, Task 2.9).
        var amount = person.PartyContributionsAmount;
        return amount.State switch
        {
            AnswerState.Unknown or AnswerState.NotAsked => LineDraft.Likely(maximum, null, null),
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

            // Ein Betrag «weiss nicht» gilt wie ein fehlender Betrag, wie beim Kanton.
            var amount = person.PartyContributionsAmount;
            switch (amount.State)
            {
                case AnswerState.Unknown:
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
