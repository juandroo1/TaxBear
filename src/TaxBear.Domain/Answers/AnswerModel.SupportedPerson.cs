using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

public static partial class AnswerModel
{
    /// <summary>
    /// Unterstützte Person: Beziehung, Erwerbsunfähigkeit, Bedürftigkeit, Pflege oder Heim, Leistungen
    /// (<c>abzuege.md</c>, Abschnitt K, «Unterstützungsabzug», und Abschnitt D).
    /// </summary>
    private static IEnumerable<FieldDefinition> SupportedPersonFields()
    {
        var f = new FieldFactory<SupportedPersonAnswers>(ScopeKind.SupportedPerson);
        return
        [
            f.Choice(
                "relationship",
                "Beziehung zur steuerpflichtigen Person: child eigenes Kind, z. B. volljährig ohne Ausbildung; descendant "
                + "anderer Nachkomme, z. B. Enkelkind; parent Elternteil; other_relative andere verwandte Person; partner "
                + "Partnerin oder Partner im Konkubinat; other andere Person",
                AnswerNames.SupportedRelationship,
                static s => s.Relationship,
                static (s, v) => s with { Relationship = v }),
            f.Choice(
                "incapacity",
                "Grund, weshalb die Person ganz oder teilweise erwerbsunfähig ist: minor minderjährig; first_education "
                + "volljährig in Erstausbildung; retirement_age im Rentenalter; illness_or_disability Krankheit oder "
                + "Behinderung; unemployed arbeitslos; single_parent alleinerziehend mit Betreuungspflichten; asylum_seeker "
                + "asylsuchend und darf aus ausländerrechtlichen Gründen nicht arbeiten; none keiner",
                AnswerNames.Incapacity,
                static s => s.Incapacity,
                static (s, v) => s with { Incapacity = v }),
            f.Choice(
                "marital_status",
                "Zivilstand der unterstützten Person; married gilt auch für die eingetragene Partnerschaft",
                AnswerNames.MaritalStatus,
                static s => s.MaritalStatus,
                static (s, v) => s with { MaritalStatus = v }),
            f.Integer(
                "children_count",
                "Kinder der unterstützten Person, für die sie den Kinder- oder den Unterstützungsabzug geltend machen kann; "
                + "sie erhöhen die Grenze für ihr Einkommen",
                Unit.Count,
                NumberLimits.NonNegativeInteger(),
                static s => s.ChildrenCount,
                static (s, v) => s with { ChildrenCount = v }),
            f.Amount(
                "income",
                "Einkommen der unterstützten Person im Steuerjahr; bei Verheirateten das Einkommen beider Ehegatten zusammen",
                static s => s.Income,
                static (s, v) => s with { Income = v }),
            f.Amount(
                "wealth",
                "Reinvermögen der unterstützten Person",
                static s => s.Wealth,
                static (s, v) => s with { Wealth = v }),
            f.YesNo(
                "abroad",
                "Die unterstützte Person lebt im Ausland",
                static s => s.Abroad,
                static (s, v) => s with { Abroad = v }),
            f.Choice(
                "social_benefits",
                "Leistungen an die unterstützte Person: social_assistance Sozialhilfe; supplementary_benefits "
                + "Ergänzungsleistungen; none keine",
                AnswerNames.SocialBenefits,
                static s => s.SocialBenefits,
                static (s, v) => s with { SocialBenefits = v }),
            f.MultiChoice(
                "care_needs",
                "Pflege oder Behinderung, mehrere Werte möglich: permanent_care dauernd pflegebedürftig; nursing_home lebt auf "
                + "Kosten der steuerpflichtigen Person in einem Heim oder an einem Pflegeplatz; disability Behinderung mit "
                + "Mehrkosten",
                AnswerNames.CareNeeds,
                static s => s.CareNeeds,
                static (s, v) => s with { CareNeeds = v }),
            f.YesNo(
                "lives_with_me",
                "Die unterstützte Person lebt bei mir bzw. uns bzw. ist dort gemeldet",
                static s => s.LivesWithMe,
                static (s, v) => s with { LivesWithMe = v }),
            f.Amount(
                "support",
                "Leistungen an die unterstützte Person im Steuerjahr, einschliesslich der Krankheits- und "
                + "behinderungsbedingten Kosten, die ich bzw. wir für sie tragen; bei einem Ehepaar die Leistungen an beide "
                + "zusammen",
                static s => s.Support,
                static (s, v) => s with { Support = v }),
            f.YesNo(
                "consideration",
                "Den Leistungen stehen Gegenleistungen gegenüber, z. B. die Führung des Haushalts",
                static s => s.Consideration,
                static (s, v) => s with { Consideration = v }),
            f.Amount(
                "disability_costs_amount",
                "Selbst getragene behinderungsbedingte Kosten der unterstützten Person im Steuerjahr",
                static s => s.DisabilityCostsAmount,
                static (s, v) => s with { DisabilityCostsAmount = v }),
        ];
    }
}
