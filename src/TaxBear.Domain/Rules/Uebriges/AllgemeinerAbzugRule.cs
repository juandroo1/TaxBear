using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Uebriges;

/// <summary>
/// Allgemeiner Abzug (abzuege.md, Abschnitt G; Entscheidungsprotokoll vom 2026-12-13, Task 2.8), nur beim Kanton: ein fester
/// Betrag, den die Steuerverwaltung jeder selbständig veranlagten Person von Amtes wegen gewährt, ohne Bedingung. Ab 2027
/// auch vom Vermögen, ausser für gemeinsam veranlagte Ehegatten: Für sie gilt dort der Abzug für Verheiratete (StG Art. 64
/// Abs. 1 Bst. a und c; Entscheidungsprotokoll vom 2026-12-23, Task 2.12). Ob es ihn gibt, sagt die Steuerart im Katalog.
/// </summary>
internal sealed class AllgemeinerAbzugRule : HouseholdRule
{
    private const string Amount = "allgemeiner_abzug.betrag";
    private const string WealthAmount = "allgemeiner_abzug.vermoegen";

    public override string Id => "allgemeiner-abzug";

    public override IReadOnlyCollection<string> InputFields { get; } = ["household.marital_status"];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [new(JurisdictionId.Be, Amount), new(JurisdictionId.Be, WealthAmount)];

    public override IReadOnlyCollection<RuleVariant> Variants { get; } =
        [new(new(JurisdictionId.Be, WealthAmount), [], [new(JurisdictionId.Be, WealthAmount)])];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        if (household.TaxKind != TaxKind.Wealth)
        {
            var amount = household.Number(Amount);
            return LineDraft.Automatic(amount, amount, null);
        }

        var married = Conditions.Is(household.Profile.MaritalStatus, MaritalStatus.Married);
        if (married == true)
        {
            return LineDraft.NotApplicable;
        }

        var wealth = household.Number(WealthAmount);
        var draft = LineDraft.Automatic(wealth, wealth, null);
        return married is null ? draft.Open("household.marital_status", Scope.Household) : draft;
    }
}
