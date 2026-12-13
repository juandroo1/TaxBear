using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Vorsorge;

/// <summary>
/// Beiträge an die 2. Säule, die nicht im Lohnausweis stehen (abzuege.md, Abschnitt B; Entscheidungsprotokoll vom
/// 2026-12-13, Task 2.10): je Person der ganze Betrag, ohne Höchstbetrag (StG Art. 38 Abs. 1 Bst. d; DBG Art. 33 Abs. 1
/// Bst. d). Die Erwerbssituation prüft die Regel nicht: Den Abzug gibt es für alle, die solche Beiträge leisten (WL 2025,
/// S. 191); Selbständige geben nur den Arbeitnehmeranteil an. Die übrigen Bedingungen stehen auf der Karte.
/// </summary>
internal sealed class BvBeitraegeRule : PersonRule
{
    public override string Id => "bv-beitraege";

    public override IReadOnlyCollection<string> InputFields { get; } =
        ["household.persons", "person.pension_contributions", "person.pension_contributions_amount"];

    // Der Parameter zum Arbeitgeberanteil ohne Personal dient nur dem Erklärtext.
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var person = context.Person;
        switch (Conditions.Holds(person.PensionContributions))
        {
            case false:
                return LineDraft.NotApplicable;
            case null:
                return LineDraft.Likely(null, null, null).Open("person.pension_contributions", context.Scope);
        }

        // Der Betrag bestimmt nur den Betrag: Fehlt er oder ist er «weiss nicht», fehlt der abziehbare Betrag.
        var amount = person.PensionContributionsAmount;
        return amount.IsAnswered && amount.Value <= 0 ? LineDraft.NotApplicable : LineDraft.Likely(null, amount.ValueOrNull, null);
    }
}
