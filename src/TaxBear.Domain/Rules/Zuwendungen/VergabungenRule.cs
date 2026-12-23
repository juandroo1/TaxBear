using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Zuwendungen;

/// <summary>
/// Vergabungen (abzuege.md, Abschnitt E; Entscheidungsprotokoll vom 2026-12-13, Task 2.8): Spenden an steuerbefreite
/// Institutionen und an das Gemeinwesen, wenn sie zusammen den Mindestbetrag erreichen, abziehbar bis zum Prozentsatz des
/// Reineinkommens der Steuerhoheit (Frage 28).
/// </summary>
internal sealed class VergabungenRule : HouseholdRule
{
    private const string Minimum = "vergabungen.min";
    private const string Percent = "vergabungen.max_prozent";

    public override string Id => "vergabungen";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.donations",
        "household.donations_amount",
        "household.net_income_be",
        "household.net_income_ch",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Minimum),
        new(JurisdictionId.Be, Percent),
        new(JurisdictionId.Ch, Minimum),
        new(JurisdictionId.Ch, Percent),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var donations = Conditions.Holds(profile.Donations);
        if (donations == false)
        {
            return LineDraft.NotApplicable;
        }

        var percent = household.Number(Percent);
        var netIncome = (household.IsCanton ? profile.NetIncomeBe : profile.NetIncomeCh).ValueOrNull;
        var limit = netIncome * percent / 100;
        var formula = Values.Calculation("berechnungsweise", Values.Of("prozent", percent, Unit.Percent));
        var minimum = household.Number(Minimum);
        if (donations is null)
        {
            return LineDraft.Likely(limit, null, formula).Open("household.donations", Scope.Household);
        }

        // Fehlt der Betrag, steht der Mindestbetrag als Bedingung auf der Karte (wie beim Einkauf in die Säule 3a).
        var amount = profile.DonationsAmount;
        switch (amount.State)
        {
            case AnswerState.Unknown:
                return LineDraft.Likely(limit, null, formula).Open("household.donations_amount", Scope.Household);
            case AnswerState.NotAsked:
                return LineDraft.Likely(limit, null, formula);
        }

        // Spenden unter dem Mindestbetrag sind nicht abziehbar (StG Art. 38a Abs. 1 Bst. a; DBG Art. 33a).
        if (minimum is not { } floor || amount.Value < floor)
        {
            return LineDraft.NotApplicable;
        }

        if (limit is not { } cap)
        {
            return LineDraft.Likely(null, null, formula) with { Pending = PendingAmount.Of([amount], (!(household.IsCanton ? profile.NetIncomeBe : profile.NetIncomeCh).IsAnswered, household.IsCanton ? "household.net_income_be" : "household.net_income_ch", Scope.Household)) };
        }

        var deductible = Math.Min(amount.Value, cap);
        return LineDraft.Likely(limit, deductible, Values.Calculation(
            "prozent",
            Values.Chf("spenden", amount.Value),
            Values.Of("prozent", percent, Unit.Percent),
            Values.Chf("reineinkommen", netIncome),
            Values.Chf("hoechstbetrag", cap),
            Values.Chf("abzug", deductible)));
    }
}
