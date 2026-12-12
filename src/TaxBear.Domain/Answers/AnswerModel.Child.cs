using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

public static partial class AnswerModel
{
    /// <summary>
    /// Kind: Alter, Kindesverhältnis, Zuordnung bei getrennt veranlagten Eltern, Ausbildung, Einkommen und Vermögen,
    /// Drittbetreuung, Gesundheit (<c>abzuege.md</c>, Abschnitte I bis K und D).
    /// </summary>
    private static IEnumerable<FieldDefinition> ChildFields()
    {
        var f = new FieldFactory<ChildAnswers>(ScopeKind.Child);
        return
        [
            f.Year(
                "birth_year",
                "Jahrgang",
                static c => c.BirthYear,
                static (c, v) => c with { BirthYear = v }),
            f.Derived(
                "age",
                "Alter, das das Kind im Steuerjahr erreicht: Steuerjahr minus Jahrgang",
                Unit.Years,
                ["child.birth_year"],
                static (c, taxYear) => c.AgeIn(taxYear)),
            f.Integer(
                "birth_month",
                "Geburtsmonat, nötig im Jahr, in dem das Kind eine Altersgrenze erreicht",
                unit: null,
                new NumberLimits(1, 12),
                static c => c.BirthMonth,
                static (c, v) => c with { BirthMonth = v }),
            f.Choice(
                "relationship",
                "Kindesverhältnis: own eigenes, auch adoptiertes Kind, bei Ehepaaren gemeinsames; stepchild Kind nur eines der "
                + "Ehegatten; foster Pflegekind",
                AnswerNames.ChildRelationship,
                static c => c.Relationship,
                static (c, v) => c with { Relationship = v }),
            f.Choice(
                "other_parent",
                "Der andere Elternteil: spouse der Ehegatte; partner die Partnerin oder der Partner im gleichen Haushalt "
                + "(Konkubinat); separate_household lebt in einem anderen Haushalt; none es gibt keinen, z. B. weil er "
                + "verstorben ist",
                AnswerNames.OtherParent,
                static c => c.OtherParent,
                static (c, v) => c with { OtherParent = v }),
            f.Choice(
                "custody",
                "Elterliche Sorge: joint gemeinsam; mine allein bei mir bzw. uns; other_parent allein beim anderen Elternteil",
                AnswerNames.Custody,
                static c => c.Custody,
                static (c, v) => c with { Custody = v }),
            f.Choice(
                "lives_with",
                "Wo das Kind am Ende des Steuerjahrs lebt bzw. gemeldet ist: me bei mir bzw. uns; other_parent beim anderen "
                + "Elternteil; alternating abwechselnd bei beiden; elsewhere anderswo, z. B. in einer eigenen Wohnung",
                AnswerNames.LivesWith,
                static c => c.LivesWith,
                static (c, v) => c with { LivesWith = v }),
            f.Choice(
                "maintenance",
                "Unterhaltsbeiträge für das Kind (Kinderalimente) oder Unterhaltsleistungen an das volljährige Kind: by_me ich "
                + "bzw. wir bezahlen sie; to_me ich bzw. wir erhalten sie; none keine",
                AnswerNames.Maintenance,
                static c => c.Maintenance,
                static (c, v) => c with { Maintenance = v }),
            f.Amount(
                "maintenance_amount",
                "Unterhaltsbeiträge bzw. -leistungen für das Kind im Steuerjahr, bezahlt oder erhalten",
                static c => c.MaintenanceAmount,
                static (c, v) => c with { MaintenanceAmount = v }),
            f.YesNo(
                "kesb_approved",
                "Im Konkubinat: Die Unterhaltsvereinbarung ist von der KESB genehmigt",
                static c => c.KesbApproved,
                static (c, v) => c with { KesbApproved = v }),
            f.YesNo(
                "higher_net_income",
                "Getrennt veranlagte Eltern: Ich habe das höhere Reineinkommen als der andere Elternteil",
                static c => c.HigherNetIncome,
                static (c, v) => c with { HigherNetIncome = v }),
            f.YesNo(
                "higher_contributions",
                "Volljähriges Kind, beide Eltern erbringen Unterhaltsleistungen: Meine Leistungen sind höher als die des anderen "
                + "Elternteils",
                static c => c.HigherContributions,
                static (c, v) => c with { HigherContributions = v }),
            f.Choice(
                "education",
                "Ausbildung im Steuerjahr: kindergarten Kindergarten; primary_school Primarschule; lower_secondary_school "
                + "Oberstufe der Volksschule; vocational berufliche Grundbildung, z. B. Berufslehre; middle_school Gymnasium "
                + "oder Fachmittelschule; university Universität oder Fachhochschule; higher_vocational höhere Berufsbildung; "
                + "none keine",
                AnswerNames.Education,
                static c => c.Education,
                static (c, v) => c with { Education = v }),
            f.YesNo(
                "first_education",
                "Die Ausbildung ist eine Erstausbildung",
                static c => c.FirstEducation,
                static (c, v) => c with { FirstEducation = v }),
            f.YesNo(
                "education_costs",
                "Ausbildungskosten, die die Eltern tatsächlich tragen, z. B. Fahrkosten, Verpflegung, Schulmaterial, "
                + "Schulgelder",
                static c => c.EducationCosts,
                static (c, v) => c with { EducationCosts = v }),
            f.Amount(
                "education_costs_amount",
                "Ausbildungskosten im Steuerjahr",
                static c => c.EducationCostsAmount,
                static (c, v) => c with { EducationCostsAmount = v }),
            f.Amount(
                "income",
                "Einkommen des Kindes im Steuerjahr, bei volljährigen Kindern nötig",
                static c => c.Income,
                static (c, v) => c with { Income = v }),
            f.Amount(
                "wealth",
                "Vermögen des Kindes am Ende des Steuerjahrs, bei volljährigen Kindern nötig",
                static c => c.Wealth,
                static (c, v) => c with { Wealth = v }),
            f.YesNo(
                "childcare",
                "Entgeltliche Betreuung durch Dritte, z. B. Kita, Tagesschule, Tageseltern, Nanny oder Au-pair",
                static c => c.Childcare,
                static (c, v) => c with { Childcare = v }),
            f.Amount(
                "childcare_amount",
                "Selbst getragene Kosten der Drittbetreuung im Steuerjahr, nach Abzug der Subventionen; ohne Verpflegung, ohne "
                + "Ferienbetreuung und ohne Nanny oder Au-pair (household.nanny_net_wage)",
                static c => c.ChildcareAmount,
                static (c, v) => c with { ChildcareAmount = v }),
            f.YesNo(
                "holiday_care",
                "Betreuungsangebote in den Schulferien, z. B. Tagesferien oder Ferienlager",
                static c => c.HolidayCare,
                static (c, v) => c with { HolidayCare = v }),
            f.Amount(
                "holiday_care_amount",
                "Kosten der Ferienbetreuung im Steuerjahr",
                static c => c.HolidayCareAmount,
                static (c, v) => c with { HolidayCareAmount = v }),
            f.Integer(
                "holiday_care_weeks",
                "Wochen mit Ferienbetreuung im Steuerjahr",
                unit: null,
                NumberLimits.NonNegativeInteger(53),
                static c => c.HolidayCareWeeks,
                static (c, v) => c with { HolidayCareWeeks = v }),
            f.Integer(
                "holiday_care_days",
                "Einzelne Wochentage mit Ferienbetreuung im Steuerjahr, ausserhalb ganzer Wochen",
                Unit.Days,
                NumberLimits.NonNegativeInteger(366),
                static c => c.HolidayCareDays,
                static (c, v) => c with { HolidayCareDays = v }),

            // Gesundheit
            .. HealthFields(f, static c => c.Health, static (c, health) => c with { Health = health }),
        ];
    }
}
