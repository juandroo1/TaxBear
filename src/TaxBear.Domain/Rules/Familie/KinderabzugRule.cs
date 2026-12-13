using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Kinderabzug (abzuege.md, Abschnitte I und J; Entscheidungsprotokoll vom 2026-12-12, Task 2.5): ein fester Betrag je
/// minderjähriges Kind und je Kind in Ausbildung, beim Kanton vom Einkommen und vom Vermögen, beim Bund vom Einkommen.
/// Welchen Anteil die steuerpflichtige Person erhält, legt <see cref="ChildAllocation"/> fest.
/// </summary>
internal sealed class KinderabzugRule : ChildRule
{
    private const string Amount = "kinderabzug.betrag";
    private const string WealthAmount = "kinderabzug.vermoegen";

    /// <summary>Eingaben, aus denen <see cref="Share"/> liest.</summary>
    public static IReadOnlyCollection<string> ShareInputs { get; } =
    [
        .. new[] { "household.marital_status", "child.relationship" }
            .Concat(ChildAllocation.EligibilityFields)
            .Concat(ChildAllocation.ShareFields)
            .Distinct(),
    ];

    public override string Id => "kinderabzug";

    public override IReadOnlyCollection<string> InputFields => ShareInputs;

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Amount),
        new(JurisdictionId.Be, WealthAmount),
        new(JurisdictionId.Be, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Be, ChildAllocation.WealthLimit),
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        new(JurisdictionId.Ch, Amount),
        new(JurisdictionId.Ch, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Ch, ChildAllocation.WealthLimit),
        new(JurisdictionId.Ch, ChildAllocation.MajorityAge),
    ];

    protected override LineDraft Evaluate(ChildContext child)
    {
        var findings = new ChildFindings();
        var share = Share(child, findings);
        if (share == 0)
        {
            return LineDraft.NotApplicable;
        }

        var wealth = child.TaxKind == TaxKind.Wealth;
        var amount = child.Number(wealth ? WealthAmount : Amount);

        // Ob Eltern mit je einem halben Kinderabzug je den ganzen oder den halben Abzug vom Vermögen erhalten, sagen die
        // Quellen nicht (Frage 13).
        if (wealth && share == 0.5m)
        {
            findings.Check("bitte_pruefen_vermoegen_haelftig");
            share = null;
        }

        var limit = share is { } part ? amount * part : amount;
        var calculation = share == 0.5m
            ? Values.Calculation("haelftig", Values.Chf("betrag", amount), Values.Chf("anteil", limit))
            : null;

        return findings.ApplyTo(LineDraft.Likely(limit, limit, calculation));
    }

    /// <summary>
    /// Anteil der steuerpflichtigen Person bzw. des Ehepaars am Kinderabzug bei der Steuerhoheit von
    /// <paramref name="context"/>: 1, 1/2 oder 0; <c>null</c>, wenn er offen ist. Die Texte für «Bitte prüfen» sind die des
    /// Eintrags <c>kinderabzug</c>; auch die Regel für Ausbildungskosten nutzt den Anteil.
    /// </summary>
    public static decimal? Share(ChildContext context, ChildFindings findings)
    {
        var relationship = context.Child.Relationship;
        var foster = relationship.ValueOrNull == ChildRelationship.Foster;

        // Pflegeeltern erhalten beim Bund keinen Kinderabzug (KS 30, Ziffer 10.1); für den Kanton ist es offen (Frage 31).
        if (foster && context.IsFederal)
        {
            return 0;
        }

        if (relationship.IsUnknown)
        {
            findings.Open("child.relationship", context.Scope);
        }

        // Stiefkinder: beim Bund für gemeinsam veranlagte Ehegatten (KS 30, Ziffer 10.1), beim Kanton offen (Frage 18).
        if (relationship.ValueOrNull == ChildRelationship.Stepchild)
        {
            if (context.IsCanton)
            {
                findings.Check("bitte_pruefen_stiefkind_kanton");
            }
            else
            {
                var married = Conditions.Is(context.Profile.MaritalStatus, MaritalStatus.Married);
                if (married == false)
                {
                    return 0;
                }

                if (married is null)
                {
                    findings.Open("household.marital_status", Scope.Household);
                }
            }
        }

        if (!ChildAllocation.Eligible(context, findings, out var stage))
        {
            return 0;
        }

        if (foster)
        {
            findings.Check("bitte_pruefen_pflegekind_kanton");
            return null;
        }

        return stage is { } known ? ChildAllocation.Share(context, known, findings) : null;
    }
}
