using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Einkauf in die Pensionskasse (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-12, Task 2.4): abziehbar ist
/// der Einkauf, der nicht im Lohnausweis steht, ohne festen Höchstbetrag; den möglichen Einkauf berechnet die Pensionskasse
/// (StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1 Bst. d; BVG Art. 79b Abs. 1).
/// </summary>
internal sealed class PkEinkaufRule : PersonRule
{
    public override string Id => "pk-einkauf";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.pension_buy_in",
        "person.pension_buy_in_amount",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var person = context.Person;
        if (!Conditions.YesOrUnknown(person.PensionBuyIn))
        {
            return LineDraft.NotApplicable;
        }

        var draft = LineDraft.Likely(null, person.PensionBuyInAmount.ValueOrNull, null);
        return person.PensionBuyIn.IsUnknown ? draft.Open("person.pension_buy_in", context.Scope) : draft;
    }
}
