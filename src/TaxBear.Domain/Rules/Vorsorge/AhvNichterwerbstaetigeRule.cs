using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// AHV/IV/EO-Beiträge Nichterwerbstätiger (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom 2026-12-13, Task 2.9):
/// abziehbar sind die Beiträge, die die Person als nichterwerbstätige Person oder wegen eines unbezahlten
/// Erwerbsunterbruchs bezahlt hat; das Gesetz nennt keinen Höchstbetrag (StG Art. 38 Abs. 1 Bst. d und f; DBG Art. 33
/// Abs. 1 Bst. d und f). Die Erwerbssituation prüft die Regel nicht: Die Frage nennt beide Fälle, und der Fragebogen
/// entscheidet, wem er sie stellt.
/// </summary>
internal sealed class AhvNichterwerbstaetigeRule : PersonRule
{
    public override string Id => "ahv-nichterwerbstaetige";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.ahv_non_employed",
        "person.ahv_non_employed_amount",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var person = context.Person;
        switch (Conditions.Holds(person.AhvNonEmployed))
        {
            case false:
                return LineDraft.NotApplicable;
            case null:
                return LineDraft.Likely(null, null, null).Open("person.ahv_non_employed", context.Scope);
        }

        // Fehlt der Betrag oder ist er «weiss nicht», fehlt nur der abziehbare Betrag (Entscheid «Weiss nicht» in der
        // Auswertung, Task 2.3); ohne Beiträge gibt es nichts abzuziehen.
        var amount = person.AhvNonEmployedAmount;
        return amount.IsAnswered && amount.Value <= 0
            ? LineDraft.NotApplicable
            : LineDraft.Likely(null, amount.ValueOrNull, null);
    }
}
