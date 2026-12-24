using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

public static partial class AnswerModel
{
    /// <summary>
    /// Gesundheit, gleich für Person und Kind (<c>abzuege.md</c>, Abschnitt D). Die Felder lesen und schreiben den Teil
    /// <see cref="HealthAnswers"/> des Eintrags; der Pfad nennt nur den Eintrag, z. B. <c>person.diet</c> oder <c>child.diet</c>.
    /// </summary>
    private static IEnumerable<FieldDefinition> HealthFields<TEntity>(
        FieldFactory<TEntity> f,
        Func<TEntity, HealthAnswers> health,
        Func<TEntity, HealthAnswers, TEntity> withHealth)
        where TEntity : class =>
    [
        f.YesNo(
            "health_needs",
            "Behinderung, Pflege oder ärztlich angeordnete Diät: Einstieg in die Fragen zur Gesundheit; die Regeln lesen das Feld nicht",
            e => health(e).HealthNeeds,
            (e, v) => withHealth(e, health(e) with { HealthNeeds = v })),
        f.Choice(
            "diet",
            "Ärztlich angeordnete, lebensnotwendige Diät: coeliac Zöliakie; diabetes Diabetes; other eine andere; none keine",
            AnswerNames.Diet,
            e => health(e).Diet,
            (e, v) => withHealth(e, health(e) with { Diet = v })),
        f.YesNo(
            "diet_permanent",
            "Die Diät ist andauernd",
            e => health(e).DietPermanent,
            (e, v) => withHealth(e, health(e) with { DietPermanent = v })),
        f.YesNo(
            "disability_benefits",
            "Bezieht Leistungen der Invalidenversicherung (IV) oder Hilfsmittel; die Hilflosenentschädigung steht im eigenen Feld",
            e => health(e).DisabilityBenefits,
            (e, v) => withHealth(e, health(e) with { DisabilityBenefits = v })),
        f.Choice(
            "helplessness_allowance",
            "Hilflosenentschädigung: light leichten, medium mittleren, severe schweren Grades; none keine",
            AnswerNames.HelplessnessAllowance,
            e => health(e).HelplessnessAllowance,
            (e, v) => withHealth(e, health(e) with { HelplessnessAllowance = v })),
        f.Choice(
            "care",
            "Pflege: spitex durch die Spitex; nursing_home im Alters- oder Pflegeheim; none keine",
            AnswerNames.CareSetting,
            e => health(e).Care,
            (e, v) => withHealth(e, health(e) with { Care = v })),
        f.Integer(
            "care_level",
            "Pflegestufe im Alters- oder Pflegeheim",
            Unit.Level,
            NumberLimits.NonNegativeInteger(),
            e => health(e).CareLevel,
            (e, v) => withHealth(e, health(e) with { CareLevel = v })),
        f.Integer(
            "care_minutes",
            "Pflege- und Betreuungsaufwand pro Tag, im Heim oder durch die Spitex",
            Unit.MinutesPerDay,
            NumberLimits.NonNegativeInteger(1440),
            e => health(e).CareMinutes,
            (e, v) => withHealth(e, health(e) with { CareMinutes = v })),
        f.Number(
            "hearing_loss",
            "Hörverlust",
            Unit.Decibel,
            NumberLimits.NonNegative,
            e => health(e).HearingLoss,
            (e, v) => withHealth(e, health(e) with { HearingLoss = v })),
        f.Number(
            "residual_vision",
            "Sehrest bzw. Sehvermögen, das bleibt",
            Unit.Percent,
            new NumberLimits(0, 100),
            e => health(e).ResidualVision,
            (e, v) => withHealth(e, health(e) with { ResidualVision = v })),
        f.Number(
            "visual_field",
            "Gesichtsfeld auf beiden Augen, Abstand vom Zentrum (ab 2027)",
            Unit.Degree,
            new NumberLimits(0, 90),
            e => health(e).VisualField,
            (e, v) => withHealth(e, health(e) with { VisualField = v })),
        f.YesNo(
            "dialysis",
            "Ist auf Dialyse angewiesen",
            e => health(e).Dialysis,
            (e, v) => withHealth(e, health(e) with { Dialysis = v })),
        f.YesNo(
            "interpreter_services",
            "Ist wegen einer Behinderung regelmässig auf Dolmetschdienste angewiesen (ab 2027)",
            e => health(e).InterpreterServices,
            (e, v) => withHealth(e, health(e) with { InterpreterServices = v })),
        f.YesNo(
            "medical_visits",
            "Muss wegen einer Behinderung regelmässig medizinische Einrichtungen aufsuchen, in der Regel mindestens einmal pro Woche (ab 2027)",
            e => health(e).MedicalVisits,
            (e, v) => withHealth(e, health(e) with { MedicalVisits = v })),
        f.YesNo(
            "disability_costs",
            "Selbst getragene behinderungsbedingte Kosten, im Steuerjahr in Rechnung gestellt, ohne Heimkosten",
            e => health(e).DisabilityCosts,
            (e, v) => withHealth(e, health(e) with { DisabilityCosts = v })),
        f.Amount(
            "disability_costs_amount",
            "Behinderungsbedingte Kosten nach Abzug der Leistungen von Krankenkasse und anderen, ohne Heimkosten",
            e => health(e).DisabilityCostsAmount,
            (e, v) => withHealth(e, health(e) with { DisabilityCostsAmount = v })),
        f.Amount(
            "nursing_home_costs",
            "Selbst getragene Kosten des Alters- oder Pflegeheims im Steuerjahr",
            e => health(e).NursingHomeCosts,
            (e, v) => withHealth(e, health(e) with { NursingHomeCosts = v })),
        f.YesNo(
            "nursing_home_disability",
            "Der Heimaufenthalt geht direkt auf eine Behinderung zurück",
            e => health(e).NursingHomeDisability,
            (e, v) => withHealth(e, health(e) with { NursingHomeDisability = v })),
    ];
}
