using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Einkauf in die Säule 3a (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-12, Task 2.4): im Steuerjahr zu
/// Beiträgen berechtigt, der ordentliche Beitrag voll einbezahlt und eine Lücke ab dem ersten Lückenjahr möglich; abziehbar
/// der Einkauf bis zum kleinen Höchstbetrag, auch ohne Pensionskasse (BVV 3 Art. 7a; KS 18a, Ziffer 5.6). Die Summe der
/// Lücken kennt TaxBear nicht; die Bedingung steht auf der Karte. Tipp fürs nächste Jahr, wenn die Person im Steuerjahr
/// sicher berechtigt ist und weniger als den vollen Beitrag einbezahlt hat: Die Lücke kann sie später mit einem Einkauf
/// ausgleichen (BVV 3 Art. 7a; KS 18a, Ziffer 5.6; Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
/// </summary>
internal sealed class Saeule3aEinkaufRule : PersonRule
{
    private const string FirstGapYear = "saeule3a_einkauf.erstes_luecken_jahr";
    private const string EntitlementMessage = "bitte_pruefen_berechtigung";
    private const string GapTip = "luecke_ausgleichen";

    public override string Id => "saeule-3a-einkauf";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. Pillar3a.InputFields,
        "person.pillar_3a_buy_in",
        "person.pillar_3a_buy_in_amount",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Pillar3a.MaxWithFund),
        new(JurisdictionId.Be, Pillar3a.MaxWithoutFund),
        new(JurisdictionId.Be, Pillar3a.PercentWithoutFund),
        new(JurisdictionId.Be, Pillar3a.YearsAfterReferenceAge),
        new(JurisdictionId.Be, FirstGapYear),
        new(JurisdictionId.Ch, Pillar3a.MaxWithFund),
        new(JurisdictionId.Ch, Pillar3a.MaxWithoutFund),
        new(JurisdictionId.Ch, Pillar3a.PercentWithoutFund),
        new(JurisdictionId.Ch, Pillar3a.YearsAfterReferenceAge),
        new(JurisdictionId.Ch, FirstGapYear),
    ];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var person = context.Person;
        if (!Conditions.YesOrUnknown(person.Pillar3aBuyIn))
        {
            return LineDraft.NotApplicable;
        }

        // Eine Lücke gibt es frühestens im Vorjahr und nicht vor dem ersten Lückenjahr; ohne Wert des Parameters keine.
        if (context.Number(FirstGapYear) is not { } firstGapYear || context.TaxYear - 1 < firstGapYear)
        {
            return LineDraft.NotApplicable;
        }

        // Im Steuerjahr zu Beiträgen berechtigt, mit vollem ordentlichem Beitrag (BVV 3 Art. 7a Abs. 1 Bst. c).
        var regular = Pillar3a.Contribution(context);
        var paid = person.Pillar3aAmount;
        if (!regular.Applies || (paid.IsAnswered && regular.Limit is { } full && paid.Value < full))
        {
            return LineDraft.NotApplicable;
        }

        var max = context.Number(Pillar3a.MaxWithFund);
        var buyIn = person.Pillar3aBuyInAmount.ValueOrNull;
        var draft = LineDraft.Likely(
            max,
            buyIn is { } amount && max is { } cap ? Math.Min(amount, cap) : null,
            Values.Calculation("hoechstbetrag", Values.Chf("hoechstbetrag", max)));
        if (person.Pillar3aBuyIn.IsUnknown)
        {
            draft = draft.Open("person.pillar_3a_buy_in", context.Scope);
        }

        foreach (var answer in regular.OpenAnswers)
        {
            draft = draft.Open(answer.Field, answer.Scope);
        }

        if (paid.IsUnknown)
        {
            draft = draft.Open("person.pillar_3a_amount", context.Scope);
        }

        return regular.OpenQuestions.Any(Pillar3a.ConcernsEntitlement) ? draft.Check(EntitlementMessage) : draft;
    }

    // Eine Lücke gibt es frühestens im ersten Lückenjahr; ohne Wert des Parameters keine.
    protected override IEnumerable<string> Tips(PersonContext context) =>
        context.Number(FirstGapYear) is { } firstGapYear && context.TaxYear >= firstGapYear && Pillar3a.HasGap(context) ? [GapTip] : [];
}
