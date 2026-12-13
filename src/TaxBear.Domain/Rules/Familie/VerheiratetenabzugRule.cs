using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Abzug für Verheiratete (abzuege.md, Abschnitt G; Entscheidungsprotokoll vom 2026-12-12, Task 2.5): für gemeinsam
/// veranlagte Ehegatten, auch mit je eigenem Haushalt, beim Kanton vom Einkommen und vom Vermögen, beim Bund vom
/// Einkommen. Die Steuerverwaltung gewährt ihn von Amtes wegen.
/// </summary>
internal sealed class VerheiratetenabzugRule : HouseholdRule
{
    private const string IncomeAmount = "verheiratetenabzug.einkommen";
    private const string WealthAmount = "verheiratetenabzug.vermoegen";

    public override string Id => "verheiratetenabzug";

    public override IReadOnlyCollection<string> InputFields { get; } = ["household.marital_status"];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, IncomeAmount),
        new(JurisdictionId.Be, WealthAmount),
        new(JurisdictionId.Ch, IncomeAmount),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var married = Conditions.Is(household.Profile.MaritalStatus, MaritalStatus.Married);
        if (married == false)
        {
            return LineDraft.NotApplicable;
        }

        var amount = household.Number(household.TaxKind == TaxKind.Wealth ? WealthAmount : IncomeAmount);
        var draft = LineDraft.Automatic(amount, amount, null);
        return married is null ? draft.Open("household.marital_status", Scope.Household) : draft;
    }
}
