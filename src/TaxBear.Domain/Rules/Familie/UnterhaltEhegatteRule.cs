using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Unterhaltsbeiträge an den geschiedenen oder getrennt lebenden Ehegatten (abzuege.md, Abschnitt K; Entscheidungsprotokoll
/// vom 2026-12-13, Task 2.6): der bezahlte Betrag, ohne Höchstbetrag (StG Art. 38 Abs. 1 Bst. c; DBG Art. 33 Abs. 1 Bst. c).
/// Den Zivilstand liest die Regel nicht, weil auch eine wieder verheiratete Person einem früheren Ehegatten Unterhalt zahlen
/// kann.
/// </summary>
internal sealed class UnterhaltEhegatteRule : PersonRule
{
    public override string Id => "unterhalt-ehegatte";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.spouse_maintenance",
        "person.spouse_maintenance_amount",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext person)
    {
        var answers = person.Person;
        if (!Conditions.YesOrUnknown(answers.SpouseMaintenance))
        {
            return LineDraft.NotApplicable;
        }

        var draft = LineDraft.Likely(null, answers.SpouseMaintenanceAmount.ValueOrNull, null);
        return answers.SpouseMaintenance.IsUnknown ? draft.Open("person.spouse_maintenance", person.Scope) : draft;
    }
}
