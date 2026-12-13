using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Auswärtige Ausbildung und zusätzliche Ausbildungskosten der Kinder (abzuege.md, Abschnitte I und J;
/// Entscheidungsprotokoll vom 2026-12-13, Task 2.6), nur beim Kanton: die tatsächlichen Mehrkosten einer Ausbildung bis zum
/// Höchstbetrag je Kind. Ob der Abzug gilt und zu welchem Anteil, folgt dem Kinderabzug des Kantons: ganz ergibt den
/// Höchstbetrag, halb den halben (StG Art. 40 Abs. 4, 8 und 9); hat die Person für ein volljähriges Kind sicher den
/// Unterstützungsabzug, ebenfalls den halben (Entscheidungsprotokoll vom 2026-12-13, Task 2.8). Wer für das Kind
/// Kinderalimente abzieht, hat keinen Kinderabzug und damit auch diesen Abzug nicht.
/// </summary>
internal sealed class AuswaertigeAusbildungRule : ChildRule
{
    private const string Max = "ausbildungskosten.max";
    private const string NoMealsUntil = "ausbildungskosten.keine_verpflegung_bis_lebensjahr";
    private const string CareBefore = "ausbildungskosten.betreuung_vor_alter";

    private const string AgeMessage = "bitte_pruefen_altersgrenze";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";
    private const string SupportMessage = "bitte_pruefen_unterstuetzungsabzug";

    public override string Id => "auswaertige-ausbildung";

    public override IReadOnlyCollection<string> InputFields { get; } =
        [.. KinderabzugRule.ShareInputs.Concat(SupportDeduction.ChildFields).Concat(["child.education_costs", "child.education_costs_amount"]).Distinct()];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel den Anteil am Kinderabzug und den Unterstützungsabzug des Kantons bestimmt; sie
    /// stehen deshalb auch bei diesem Abzug im Katalog (Entscheidungsprotokoll vom 2026-12-13, Tasks 2.6 und 2.8).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Max),
        new(JurisdictionId.Be, NoMealsUntil),
        new(JurisdictionId.Be, CareBefore),
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Be, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Be, ChildAllocation.WealthLimit),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        .. SupportDeduction.Keys.Select(key => new ParameterRef(JurisdictionId.Be, key)),
    ];

    protected override LineDraft Evaluate(ChildContext context)
    {
        var child = context.Child;
        var scope = context.Scope;

        // Anteil am Kinderabzug; seine Hinweise stehen beim Kinderabzug, hier ein Verweis darauf.
        var allocation = new ChildFindings();
        var share = KinderabzugRule.Share(context, allocation);
        var findings = new ChildFindings();
        findings.Add(allocation, _ => ChildDeductionMessage);
        if (share is null)
        {
            findings.Check(ChildDeductionMessage);
        }

        // Erbringen für ein Kind, das im Steuerjahr volljährig wird oder volljährig ist, beide Eltern Unterhaltsleistungen,
        // hat vielleicht der eine den Kinder- und der andere den Unterstützungsabzug; dann kann jeder den halben Höchstbetrag
        // abziehen (StG Art. 40 Abs. 9). Ohne Kinderabzug bleibt so höchstens der halbe Höchstbetrag: sicher, wenn die
        // Person den Unterstützungsabzug hat, gar keiner, wenn sie ihn nicht hat. Für den Elternteil mit Kinderabzug bleibt
        // offen, ob der andere ihn hat.
        var bothContribute = ChildAllocation.BothContribute(context);
        if (share == 0 && !bothContribute)
        {
            return LineDraft.NotApplicable;
        }

        var supportOpen = bothContribute;
        if (share == 0)
        {
            var support = SupportDeduction.ForChild(context);
            if (!support.Applies)
            {
                return LineDraft.NotApplicable;
            }

            supportOpen = support.Status == Applicability.NeedsCheck;
        }

        // Eine Ausbildung und Kosten dafür.
        switch (child.Education.State)
        {
            case AnswerState.Unknown:
                findings.Open("child.education", scope);
                break;
            case AnswerState.Answered when child.Education.Value != Education.None:
                break;
            default:
                return LineDraft.NotApplicable;
        }

        var costs = Conditions.Holds(child.EducationCosts);
        if (costs == false)
        {
            return LineDraft.NotApplicable;
        }

        if (costs is null)
        {
            findings.Open("child.education_costs", scope);
        }

        if (supportOpen)
        {
            findings.Check(SupportMessage);
        }

        // Im Jahr, in dem das Kind eine Altersgrenze des Abzugs erreicht, ist offen, ob sie ab dem Geburtstag oder für das
        // ganze Jahr gilt (Frage 14).
        var noMealsUntil = context.Number(NoMealsUntil);
        var careBefore = context.Number(CareBefore);
        var age = child.AgeIn(context.TaxYear);
        if (age.IsAnswered && (age.Value == noMealsUntil || age.Value == careBefore))
        {
            findings.Check(AgeMessage);
        }

        var max = context.Number(Max);
        var half = share is 0.5m or 0m;
        var limit = half ? max * 0.5m : max;
        var amount = costs == true ? child.EducationCostsAmount.ValueOrNull : null;
        var deductible = amount is { } paid && limit is { } cap ? Math.Min(paid, cap) : (decimal?)null;
        var calculation = half ? Values.Calculation("haelftig", Values.Chf("betrag", max), Values.Chf("anteil", limit)) : null;

        return findings.ApplyTo(LineDraft.Likely(limit, deductible, calculation));
    }
}
