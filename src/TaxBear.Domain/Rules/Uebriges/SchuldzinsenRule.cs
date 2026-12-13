using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Uebriges;

/// <summary>
/// Private Schuldzinsen (abzuege.md, Abschnitt F; Entscheidungsprotokoll vom 2026-12-13, Task 2.8): abziehbar bis zu den
/// steuerbaren Vermögenserträgen der Steuerhoheit plus dem Zuschlag. Fehlen die Vermögenserträge, bleibt der Höchstbetrag
/// offen; Zinsen bis zum Zuschlag sind dann trotzdem ganz abziehbar (K3).
/// </summary>
internal sealed class SchuldzinsenRule : HouseholdRule
{
    private const string Surcharge = "schuldzinsen.zuschlag";

    public override string Id => "schuldzinsen";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.debt_interest",
        "household.debt_interest_amount",
        "household.investment_income_be",
        "household.investment_income_ch",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Surcharge),
        new(JurisdictionId.Ch, Surcharge),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var interest = Conditions.Holds(profile.DebtInterest);
        if (interest == false)
        {
            return LineDraft.NotApplicable;
        }

        var surcharge = household.Number(Surcharge);
        var income = (household.IsCanton ? profile.InvestmentIncomeBe : profile.InvestmentIncomeCh).ValueOrNull;
        var limit = income + surcharge;
        var formula = Values.Calculation("berechnungsweise", Values.Chf("zuschlag", surcharge));
        if (interest is null)
        {
            return LineDraft.Likely(limit, null, formula).Open("household.debt_interest", Scope.Household);
        }

        var amount = profile.DebtInterestAmount;
        switch (amount.State)
        {
            case AnswerState.Unknown:
                return LineDraft.Likely(limit, null, formula).Open("household.debt_interest_amount", Scope.Household);
            case AnswerState.NotAsked:
                return LineDraft.Likely(limit, null, formula);
        }

        if (amount.Value <= 0)
        {
            return LineDraft.NotApplicable;
        }

        if (limit is { } cap)
        {
            var deductible = Math.Min(amount.Value, cap);
            return LineDraft.Likely(limit, deductible, Values.Calculation(
                "ertraege",
                Values.Chf("zinsen", amount.Value),
                Values.Chf("ertraege", income),
                Values.Chf("zuschlag", surcharge),
                Values.Chf("hoechstbetrag", cap),
                Values.Chf("abzug", deductible)));
        }

        // Ohne Vermögenserträge sind Zinsen bis zum Zuschlag sicher ganz abziehbar.
        return surcharge is { } floor && amount.Value <= floor
            ? LineDraft.Likely(null, amount.Value, Values.Calculation(
                "unter_zuschlag",
                Values.Chf("zinsen", amount.Value),
                Values.Chf("zuschlag", floor),
                Values.Chf("abzug", amount.Value)))
            : LineDraft.Likely(null, null, formula);
    }
}
