using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Familie;

namespace TaxBear.Domain.Rules.Uebriges;

/// <summary>
/// Abzug für kleine bis mittlere Einkommen (abzuege.md, Abschnitt G; Entscheidungsprotokoll vom 2026-12-13, Task 2.8), nur
/// beim Kanton und von Amtes wegen: ein Grundbetrag nach Zivilstand mit Zuschlägen je Kind, solange das anrechenbare
/// Einkommen die Grenze nicht übersteigt. Darüber sinkt er; TaxBear zeigt dann nur den vollen Abzug als Höchstbetrag, weil
/// offen ist, ob ein angefangener Schritt zählt (Frage 36).
/// </summary>
internal sealed class KleineEinkommenRule : HouseholdRule
{
    private const string AmountSingle = "kleine_einkommen.betrag_alleinstehend";
    private const string AmountMarried = "kleine_einkommen.betrag_verheiratet";
    private const string PerChild = "kleine_einkommen.zuschlag_kind";
    private const string LimitSingle = "kleine_einkommen.grenze_alleinstehend";
    private const string LimitMarried = "kleine_einkommen.grenze_verheiratet";
    private const string WealthPercent = "kleine_einkommen.vermoegen_prozent";
    private const string Step = "kleine_einkommen.reduktion_schritt";
    private const string ReductionSingle = "kleine_einkommen.reduktion_alleinstehend";
    private const string ReductionMarried = "kleine_einkommen.reduktion_verheiratet";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";
    private const string SupportMessage = "bitte_pruefen_unterstuetzungsabzug";
    private const string SupportedChildMessage = "bitte_pruefen_unterstuetztes_kind";

    public override string Id => "kleine-einkommen";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[]
        {
            "household.marital_status",
            "household.living_arrangement",
            "household.taxable_income_be",
            "household.taxable_wealth_be",
            "supported_person.lives_with_me",
        }
            .Concat(KinderabzugRule.ShareInputs)
            .Concat(SupportDeduction.ChildFields)
            .Concat(SupportDeduction.SupportedPersonFields)
            .Distinct(),
    ];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel den Anteil am Kinderabzug und den Unterstützungsabzug bestimmt; sie stehen
    /// deshalb auch bei diesem Abzug im Katalog (Entscheidungsprotokoll vom 2026-12-13, Task 2.8).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        .. new[]
        {
            AmountSingle,
            AmountMarried,
            PerChild,
            LimitSingle,
            LimitMarried,
            WealthPercent,
            Step,
            ReductionSingle,
            ReductionMarried,
            ChildAllocation.MajorityAge,
            ChildAllocation.IncomeLimit,
            ChildAllocation.WealthLimit,
            ChildAllocation.GuideAge,
        }.Concat(SupportDeduction.Keys).Select(key => new ParameterRef(JurisdictionId.Be, key)),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;

        // Grundbetrag, Grenze und Minderung nach Zivilstand, Verheiratete auch mit je eigenem Haushalt (StG Art. 40 Abs. 6
        // und 7). Ist der Zivilstand offen, fehlen die Beträge; die Antwort bestimmt nur den Betrag.
        if (!profile.MaritalStatus.IsAnswered)
        {
            return LineDraft.Automatic(null, null, null);
        }

        var married = profile.MaritalStatus.Value == MaritalStatus.Married;
        var amount = household.Number(married ? AmountMarried : AmountSingle);
        var limit = household.Number(married ? LimitMarried : LimitSingle);
        var reduction = household.Number(married ? ReductionMarried : ReductionSingle);
        var step = household.Number(Step);
        var findings = new ChildFindings();
        var (sure, possible) = Children(household, married, findings);
        var perChild = possible > 0 ? household.Number(PerChild) : 0;
        var surcharges = perChild * (findings.IsClear ? sure : possible);
        var full = amount + surcharges;
        var withChildren = possible > 0;
        var formula = withChildren
            ? Values.Calculation(
                "berechnungsweise_kinder",
                Values.Chf("betrag", amount),
                Values.Chf("zuschlaege", surcharges),
                Values.Chf("grenze", limit),
                Values.Chf("schritt", step),
                Values.Chf("reduktion", reduction))
            : Values.Calculation(
                "berechnungsweise",
                Values.Chf("betrag", amount),
                Values.Chf("grenze", limit),
                Values.Chf("schritt", step),
                Values.Chf("reduktion", reduction));

        // Ohne steuerbares Einkommen der volle Abzug als Höchstbetrag mit der Berechnungsweise (AK-2.3).
        var taxable = profile.TaxableIncomeBe;
        if (!taxable.IsAnswered)
        {
            return findings.ApplyTo(LineDraft.Automatic(full, null, formula));
        }

        // Anrechenbar ist das steuerbare Einkommen ohne den Abzug plus ein Prozentsatz des steuerbaren Vermögens; ein
        // fehlendes Vermögen zählt als null, dann ist der Betrag nur ein Höchstbetrag.
        var wealth = profile.TaxableWealthBe;
        var percent = household.Number(WealthPercent);
        var creditable = taxable.Value + (wealth.IsAnswered ? wealth.Value * percent / 100 : 0);
        if (creditable is not { } income || limit is not { } ceiling || full is not { } maximum)
        {
            return findings.ApplyTo(LineDraft.Automatic(full, null, formula));
        }

        if (income <= ceiling)
        {
            if (!wealth.IsAnswered || !findings.IsClear)
            {
                return findings.ApplyTo(LineDraft.Automatic(maximum, null, formula));
            }

            return LineDraft.Automatic(maximum, maximum, withChildren
                ? Values.Calculation(
                    "voll_kinder",
                    Values.Chf("einkommen", income),
                    Values.Chf("grenze", ceiling),
                    Values.Chf("betrag", amount),
                    Values.Chf("zuschlaege", surcharges),
                    Values.Chf("abzug", maximum))
                : Values.Calculation(
                    "voll",
                    Values.Chf("einkommen", income),
                    Values.Chf("grenze", ceiling),
                    Values.Chf("abzug", maximum)));
        }

        // Über der Grenze: Ist der Abzug schon nach ganzen Schritten null, gibt es ihn nicht; sonst nur der Höchstbetrag
        // (Frage 36).
        if (step is { } size && size > 0 && reduction is { } cut
            && maximum - (Math.Floor((income - ceiling) / size) * cut) <= 0)
        {
            return LineDraft.NotApplicable;
        }

        return findings.ApplyTo(LineDraft.Automatic(maximum, null, formula));
    }

    /// <summary>
    /// Zuschläge in Einheiten von <c>zuschlag_kind</c>: <c>Sure</c> die sicheren, <c>Possible</c> die höchstmöglichen. Je Kind
    /// nach dem Anteil am Kinderabzug des Kantons, ganz oder halb (StG Art. 40 Abs. 8); hat die Person für ein volljähriges
    /// Kind sicher den Unterstützungsabzug, halb (Abs. 9). Für ein unterstütztes eigenes Kind, für das nur der
    /// Kinder-Haushaltsabzug zulässig ist, «Bitte prüfen» (Frage 40).
    /// </summary>
    private static (decimal Sure, decimal Possible) Children(HouseholdContext household, bool married, ChildFindings findings)
    {
        var profile = household.Profile;
        decimal sure = 0;
        decimal possible = 0;
        for (var index = 0; index < profile.Children.Count; index++)
        {
            var context = new ChildContext(profile, profile.Children[index], Scope.Child(index + 1), JurisdictionId.Be, TaxKind.Income, household.Parameters);
            var allocation = new ChildFindings();
            var share = KinderabzugRule.Share(context, allocation);
            var both = ChildAllocation.BothContribute(context);
            household.Include(context);
            if (share == 0)
            {
                if (!both)
                {
                    continue;
                }

                var support = SupportDeduction.ForChild(household, index);
                if (support.Status == Applicability.Likely)
                {
                    sure += 0.5m;
                    possible += 0.5m;
                }
                else if (support.Status == Applicability.NeedsCheck)
                {
                    findings.Check(SupportMessage);
                    possible += 0.5m;
                }

                continue;
            }

            findings.Add(allocation, _ => ChildDeductionMessage);
            if (share is null)
            {
                findings.Check(ChildDeductionMessage);
                possible += 1;
                continue;
            }

            // Für den Elternteil mit Kinderabzug bleibt offen, ob der andere den Unterstützungsabzug hat (Abs. 9).
            if (both)
            {
                findings.Check(SupportMessage);
            }

            sure += share.Value;
            possible += both ? 1 : share.Value;
        }

        // Den Kinder-Haushaltsabzug gibt es nur mit dem Abzug für Alleinstehende (StG Art. 40 Abs. 3 Bst. c).
        if (married || Conditions.Is(profile.LivingArrangement, LivingArrangement.Alone) == false)
        {
            return (sure, possible);
        }

        // Ist offen, ob die unterstützte Person ein Kind ist oder bei der Person lebt, kann der Zuschlag dazukommen; die Antwort
        // bleibt offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21, Task 002/4.5).
        for (var index = 0; index < profile.SupportedPersons.Count; index++)
        {
            var person = profile.SupportedPersons[index];
            var child = Conditions.Is(person.Relationship, SupportedRelationship.Child);
            var together = Conditions.Holds(person.LivesWithMe);
            if (child == false || together == false || !SupportDeduction.ForSupportedPerson(household, index).Applies)
            {
                continue;
            }

            var scope = Scope.SupportedPerson(index + 1);
            if (child is null)
            {
                findings.Open("supported_person.relationship", scope);
            }

            if (together is null)
            {
                findings.Open("supported_person.lives_with_me", scope);
            }

            if (child == true && together == true)
            {
                findings.Check(SupportedChildMessage);
            }

            possible += 1;
        }

        return (sure, possible);
    }
}
