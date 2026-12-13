using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Kinderalimente (abzuege.md, Abschnitte I und K; Entscheidungsprotokoll vom 2026-12-13, Task 2.6): Unterhaltsbeiträge an
/// den anderen Elternteil für ein minderjähriges Kind, der bezahlte Betrag ohne Höchstbetrag (StG Art. 38 Abs. 1 Bst. c;
/// DBG Art. 33 Abs. 1 Bst. c). Der andere Elternteil lebt in einem anderen Haushalt oder, im Konkubinat, es besteht eine von
/// der KESB genehmigte Unterhaltsvereinbarung.
/// </summary>
internal sealed class KinderalimenteRule : ChildRule
{
    private const string MajorityYearMessage = "bitte_pruefen_jahr_volljaehrigkeit";
    private const string CohabitingMessage = "bitte_pruefen_konkubinat_bund";
    private const string CustodyMessage = "bitte_pruefen_obhut_sorge";

    public override string Id => "kinderalimente";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.children",
        "child.birth_year",
        "child.other_parent",
        "child.custody",
        "child.maintenance",
        "child.maintenance_amount",
        "child.kesb_approved",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Ch, ChildAllocation.MajorityAge),
    ];

    protected override LineDraft Evaluate(ChildContext context)
    {
        var child = context.Child;
        var scope = context.Scope;
        var findings = new ChildFindings();

        // Die Person bezahlt Unterhaltsbeiträge für das Kind.
        switch (child.Maintenance.State)
        {
            case AnswerState.Unknown:
                findings.Open("child.maintenance", scope);
                break;
            case AnswerState.Answered when child.Maintenance.Value == Maintenance.ByMe:
                break;
            default:
                return LineDraft.NotApplicable;
        }

        // Für ein minderjähriges Kind: abziehbar bis zum Geburtstag, an dem es volljährig wird; in diesem Jahr «Bitte prüfen»
        // (Frage 14). Jahrgang «nicht gefragt» gilt als minderjährig.
        if (context.Number(ChildAllocation.MajorityAge) is not { } majority)
        {
            return LineDraft.NotApplicable;
        }

        var age = child.AgeIn(context.TaxYear);
        if (age.IsUnknown)
        {
            findings.Open("child.birth_year", scope);
        }
        else if (age.IsAnswered && age.Value > majority)
        {
            return LineDraft.NotApplicable;
        }
        else if (age.IsAnswered && age.Value == majority)
        {
            findings.Check(MajorityYearMessage);
        }

        // An den anderen Elternteil in einem anderen Haushalt oder, im Konkubinat, mit einer von der KESB genehmigten
        // Unterhaltsvereinbarung; das KS 30 nennt die Genehmigung für den Bund nicht (Frage 12).
        switch (child.OtherParent.State)
        {
            case AnswerState.Unknown:
                findings.Open("child.other_parent", scope);
                break;
            case AnswerState.Answered when child.OtherParent.Value == OtherParent.SeparateHousehold:
                break;
            case AnswerState.Answered when child.OtherParent.Value == OtherParent.Partner:
                switch (Conditions.Holds(child.KesbApproved))
                {
                    case null:
                        findings.Open("child.kesb_approved", scope);
                        break;
                    case false when context.IsCanton:
                        return LineDraft.NotApplicable;
                    case false:
                        findings.Check(CohabitingMessage);
                        break;
                }

                break;
            default:
                return LineDraft.NotApplicable;
        }

        // Hat die Person die elterliche Sorge allein, sagen die Quellen nicht einheitlich, ob die Kinderalimente abziehbar
        // sind (Frage 33). Elterliche Sorge «nicht gefragt» gilt als gemeinsam.
        if (child.Custody.IsUnknown)
        {
            findings.Open("child.custody", scope);
        }
        else if (child.Custody.ValueOrNull == Custody.Mine)
        {
            findings.Check(CustodyMessage);
        }

        return findings.ApplyTo(LineDraft.Likely(null, child.MaintenanceAmount.ValueOrNull, null));
    }
}
