using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Familie;

namespace TaxBear.Domain.Rules.Gesundheit;

/// <summary>
/// Krankheits- und Unfallkosten (abzuege.md, Abschnitt D; Entscheidungsprotokoll vom 2026-12-13, Task 2.7): die selbst
/// getragenen Kosten des Haushalts und die Pauschalen bei Zöliakie (Kanton) bzw. bei einer andauernden Diät (Bund), soweit
/// sie den Selbstbehalt übersteigen, einen Prozentsatz des Reineinkommens; ohne Höchstbetrag. Kinder zählen nach dem Anteil
/// am Kinderabzug. Heimkosten einer Person ohne Behinderung kennt TaxBear nicht; dann «Bitte prüfen».
/// </summary>
internal sealed class KrankheitskostenRule : HouseholdRule
{
    private const string Percent = "krankheitskosten.selbstbehalt_prozent";
    private const string CoeliacFlat = "krankheitskosten.pauschale_zoeliakie";
    private const string DietFlat = "krankheitskosten.pauschale_diaet";
    private const string LevelMessage = "bitte_pruefen_pflegestufe";
    private const string DietMessage = "bitte_pruefen_diaet_bund";
    private const string HomeCantonMessage = "bitte_pruefen_heim_kanton";
    private const string HomeFederalMessage = "bitte_pruefen_heim_bund";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";
    private const string HalfMessage = "bitte_pruefen_pauschale_halber_kinderabzug";

    /// <summary>Höchste Pflegestufe im Heim ohne Behinderung (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 2).</summary>
    public const string LevelWithoutDisability = "behinderung.pflegestufe_ohne_behinderung_bis";

    public override string Id => "krankheitskosten";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[]
        {
            "household.medical_costs",
            "household.medical_costs_amount",
            "household.net_income_be",
            "household.net_income_ch",
            "household.persons",
            "person.diet",
            "person.diet_permanent",
            "person.care",
            "person.care_level",
            "person.nursing_home_disability",
            "child.diet",
            "child.diet_permanent",
            "child.care",
            "child.care_level",
            "child.nursing_home_disability",
        }.Concat(KinderabzugRule.ShareInputs).Distinct(),
    ];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel den Anteil am Kinderabzug bestimmt; sie stehen deshalb auch bei diesem Abzug im
    /// Katalog (Entscheidungsprotokoll vom 2026-12-13, Task 2.7).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Percent),
        new(JurisdictionId.Be, CoeliacFlat),
        new(JurisdictionId.Be, LevelWithoutDisability),
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Be, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Be, ChildAllocation.WealthLimit),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        new(JurisdictionId.Ch, Percent),
        new(JurisdictionId.Ch, DietFlat),
        new(JurisdictionId.Ch, LevelWithoutDisability),
        new(JurisdictionId.Ch, ChildAllocation.MajorityAge),
        new(JurisdictionId.Ch, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Ch, ChildAllocation.WealthLimit),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var medical = Conditions.Holds(profile.MedicalCosts);
        var findings = new ChildFindings();
        decimal? flat = 0;

        // Anlässe ausser den angegebenen Kosten: eine Pauschale, ein Heim oder eine Diät, deren Kosten TaxBear nicht kennt.
        var occasion = false;
        for (var index = 0; index < profile.Persons.Count; index++)
        {
            occasion |= Health(household, profile.Persons[index].Health, "person", Scope.Person(index + 1), 1, findings, ref flat);
        }

        for (var index = 0; index < profile.Children.Count; index++)
        {
            var child = profile.Children[index];
            var context = new ChildContext(profile, child, Scope.Child(index + 1), household.Jurisdiction, TaxKind.Income, household.Parameters);
            var allocation = new ChildFindings();
            var share = KinderabzugRule.Share(context, allocation);
            household.Include(context);

            // Kinder ohne Kinderabzug machen ihre Kosten selbst geltend (WL 2026, S. 204; KS 11, Ziffer 5.2.1).
            if (share == 0)
            {
                continue;
            }

            var own = new ChildFindings();
            var childOccasion = Health(household, child.Health, "child", context.Scope, share, own, ref flat);
            if ((share is null || !allocation.IsClear) && (childOccasion || medical != false))
            {
                findings.Add(allocation, _ => ChildDeductionMessage);
                if (share is null)
                {
                    findings.Check(ChildDeductionMessage);
                }
            }

            findings.Add(own, message => message);
            occasion |= childOccasion;
        }

        if (medical == false && !occasion)
        {
            return LineDraft.NotApplicable;
        }

        if (medical is null)
        {
            findings.Open("household.medical_costs", Scope.Household);
        }

        // Abziehbar ist der Teil über dem Selbstbehalt (StG Art. 38a Abs. 1 Bst. b; DBG Art. 33 Abs. 1 Bst. h).
        decimal? amount = medical switch
        {
            true => profile.MedicalCostsAmount.ValueOrNull,
            false => 0,
            null => null,
        };
        var costs = amount + flat;
        var percent = household.Number(Percent);
        var netIncome = (household.IsCanton ? profile.NetIncomeBe : profile.NetIncomeCh).ValueOrNull;
        var retention = netIncome * percent / 100;
        if (costs is { } total && retention is { } limit && findings.IsClear && total <= limit)
        {
            return LineDraft.NotApplicable;
        }

        var deductible = costs - retention is { } rest && rest > 0 ? rest : (decimal?)null;
        var calculation = deductible is null
            ? null
            : flat > 0
                ? Values.Calculation(
                    "selbstbehalt_pauschalen",
                    Values.Chf("kosten", costs),
                    Values.Chf("pauschalen", flat),
                    Values.Of("prozent", percent, Unit.Percent),
                    Values.Chf("reineinkommen", netIncome),
                    Values.Chf("selbstbehalt", retention),
                    Values.Chf("abzug", deductible))
                : Values.Calculation(
                    "selbstbehalt",
                    Values.Chf("kosten", costs),
                    Values.Of("prozent", percent, Unit.Percent),
                    Values.Chf("reineinkommen", netIncome),
                    Values.Chf("selbstbehalt", retention),
                    Values.Chf("abzug", deductible));
        var draft = findings.ApplyTo(LineDraft.Likely(null, deductible, calculation));
        return draft.Deductible is null
            ? draft with
            {
                Calculation = Values.Calculation("berechnungsweise", Values.Of("prozent", percent, Unit.Percent)),
                Pending = PendingAmount.Of([profile.MedicalCostsAmount], (!(household.IsCanton ? profile.NetIncomeBe : profile.NetIncomeCh).IsAnswered, household.IsCanton ? "household.net_income_be" : "household.net_income_ch", Scope.Household)),
            }
            : draft;
    }

    /// <summary>
    /// Diät und Heim einer Person oder eines Kindes: Pauschalen kommen zu <paramref name="flat"/>, Hinweise zu
    /// <paramref name="findings"/>. Gibt an, ob es einen Anlass für den Abzug gibt, auch ohne angegebene Kosten.
    /// <paramref name="share"/> ist der Anteil am Kinderabzug, bei Personen 1.
    /// </summary>
    private static bool Health(HouseholdContext household, HealthAnswers health, string kind, Scope scope, decimal? share, ChildFindings findings, ref decimal? flat)
    {
        var occasion = false;

        // Diät: Die Mehrkosten stehen in den Kosten, ausser bei Zöliakie; beim Kanton bei Zöliakie eine Pauschale, beim Bund
        // bei einer andauernden Diät ausser Diabetes eine Pauschale anstelle der Mehrkosten (KS 11, Ziffer 3.2.10).
        var diet = health.Diet;
        if (diet.IsUnknown)
        {
            findings.Open($"{kind}.diet", scope);
            occasion = true;
        }
        else if (diet.IsAnswered && household.IsCanton && diet.Value == Diet.Coeliac)
        {
            occasion = true;
            AddFlat(household, CoeliacFlat, share, findings, ref flat);
        }
        else if (diet.IsAnswered && household.IsFederal && diet.Value is Diet.Coeliac or Diet.Other)
        {
            switch (Conditions.Holds(health.DietPermanent))
            {
                case null:
                    findings.Open($"{kind}.diet_permanent", scope);
                    occasion = true;
                    break;
                case true when diet.Value == Diet.Coeliac:
                    occasion = true;
                    AddFlat(household, DietFlat, share, findings, ref flat);
                    break;

                // Andere andauernde Diät: Pauschale statt der Mehrkosten in den Kosten. Zöliakie ohne andauernde Diät: Mehrkosten,
                // die nicht in den Kosten stehen.
                case true:
                case false when diet.Value == Diet.Coeliac:
                    findings.Check(DietMessage);
                    occasion = true;
                    break;
            }
        }

        // Heim ohne Behinderung: die Heimkosten abzüglich der untersten Pflegestufe (Kanton) bzw. die separat verrechneten
        // Pflegekosten (Bund); beide kennt TaxBear nicht.
        var care = health.Care;
        if (care.IsUnknown)
        {
            findings.Open($"{kind}.care", scope);
            occasion = true;
        }
        else if (care.ValueOrNull == CareSetting.NursingHome)
        {
            var threshold = household.Number(LevelWithoutDisability);
            if (!health.CareLevel.IsAnswered || threshold is null)
            {
                findings.Check(LevelMessage);
                occasion = true;
            }
            else if (health.CareLevel.Value <= threshold)
            {
                // Geht der Heimaufenthalt auf eine Behinderung zurück, zählen die Heimkosten als behinderungsbedingt.
                var disability = Conditions.Holds(health.NursingHomeDisability);
                if (disability != true)
                {
                    findings.Check(household.IsCanton ? HomeCantonMessage : HomeFederalMessage);
                    occasion = true;
                }

                if (disability is null)
                {
                    findings.Open($"{kind}.nursing_home_disability", scope);
                }
            }
        }

        return occasion;
    }

    /// <summary>
    /// Pauschale für eine Person oder ein Kind mit ganzem Kinderabzug; bei halbem Kinderabzug ist offen, ob die ganze oder
    /// die halbe gilt (Frage 35), bei offenem Anteil verweist die Zeile auf den Kinderabzug.
    /// </summary>
    private static void AddFlat(HouseholdContext household, string key, decimal? share, ChildFindings findings, ref decimal? flat)
    {
        if (share == 1)
        {
            flat += household.Number(key);
        }
        else if (share == 0.5m)
        {
            findings.Check(HalfMessage);
        }
    }
}
