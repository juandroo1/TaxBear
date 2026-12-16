namespace TaxBear.Domain.Answers;

public static partial class AnswerModel
{
    /// <summary>Haushalt: Steuerpflicht, Zivilstand und Wohnsituation, die Listen und die haushaltsweiten Themen.</summary>
    private static IEnumerable<FieldDefinition> HouseholdFields()
    {
        var f = new FieldFactory<TaxpayerProfile>(ScopeKind.Household);
        return
        [
            f.YesNo(
                "resident_in_bern",
                "Wohnsitz im Kanton Bern",
                static p => p.ResidentInBern,
                static (p, v) => p with { ResidentInBern = v }),
            f.YesNo(
                "full_year_liability",
                "Während des ganzen Steuerjahrs steuerpflichtig",
                static p => p.FullYearLiability,
                static (p, v) => p with { FullYearLiability = v }),
            f.YesNo(
                "withholding_tax",
                "Quellenbesteuert",
                static p => p.WithholdingTax,
                static (p, v) => p with { WithholdingTax = v }),
            f.YesNo(
                "ordinary_tax_return",
                "Reicht eine ordentliche Steuererklärung ein",
                static p => p.OrdinaryTaxReturn,
                static (p, v) => p with { OrdinaryTaxReturn = v }),
            f.Choice(
                "marital_status",
                "Zivilstand am Ende des Steuerjahrs; married gilt auch für die eingetragene Partnerschaft",
                AnswerNames.MaritalStatus,
                static p => p.MaritalStatus,
                static (p, v) => p with { MaritalStatus = v }),
            f.Choice(
                "living_arrangement",
                "Wohnsituation am Ende des Steuerjahrs: alone allein, allenfalls mit eigenen Kindern oder unterstützten Personen; "
                + "concubinage im Konkubinat; shared mit weiteren Personen, die nicht unterstützt werden, z. B. in einer "
                + "Wohngemeinschaft; with_spouse mit dem Ehegatten; separate_households Ehegatten mit je eigenem Haushalt",
                AnswerNames.LivingArrangement,
                static p => p.LivingArrangement,
                static (p, v) => p with { LivingArrangement = v }),
            f.MultiChoice(
                "partner_situation",
                "Im Konkubinat: Die Partnerin oder der Partner ist erwerbstätig, in Ausbildung, arbeitslos, erwerbsunfähig oder "
                + "wegen der Erwerbsunfähigkeit auch betreuungsunfähig (unable_to_care); mehrere Werte möglich",
                AnswerNames.PartnerSituation,
                static p => p.PartnerSituation,
                static (p, v) => p with { PartnerSituation = v }),
            f.List<PersonAnswers>(
                "persons",
                "Steuerpflichtige Personen: eine, bei Ehepaaren zwei",
                ScopeKind.Person,
                minItems: 1,
                maxItems: 2,
                static p => p.Persons,
                static (p, v) => p with { Persons = v }),
            f.List<ChildAnswers>(
                "children",
                "Eigene Kinder, Stief- und Pflegekinder, auch volljährige",
                ScopeKind.Child,
                minItems: 0,
                maxItems: null,
                static p => p.Children,
                static (p, v) => p with { Children = v }),
            f.List<SupportedPersonAnswers>(
                "supported_persons",
                "Unterstützte Personen, die nicht unter den Kindern stehen, z. B. Eltern oder ein volljähriges Kind ohne Ausbildung",
                ScopeKind.SupportedPerson,
                minItems: 0,
                maxItems: null,
                static p => p.SupportedPersons,
                static (p, v) => p with { SupportedPersons = v }),
            f.Amount(
                "net_income_be",
                "Reineinkommen beim Kanton vor Abzug der Krankheits- und Unfallkosten und der Vergabungen",
                static p => p.NetIncomeBe,
                static (p, v) => p with { NetIncomeBe = v }),
            f.Amount(
                "net_income_ch",
                "Reineinkommen beim Bund vor Abzug der Krankheits- und Unfallkosten und der Vergabungen",
                static p => p.NetIncomeCh,
                static (p, v) => p with { NetIncomeCh = v }),
            f.Amount(
                "taxable_income_be",
                "Steuerbares Einkommen beim Kanton, ohne den Abzug für kleine bis mittlere Einkommen",
                static p => p.TaxableIncomeBe,
                static (p, v) => p with { TaxableIncomeBe = v }),
            f.Amount(
                "taxable_wealth_be",
                "Steuerbares Vermögen beim Kanton",
                static p => p.TaxableWealthBe,
                static (p, v) => p with { TaxableWealthBe = v }),
            f.Amount(
                "investment_income_be",
                "Steuerbare Vermögenserträge beim Kanton, z. B. aus Wertschriften, Eigenmietwert, Vermietung",
                static p => p.InvestmentIncomeBe,
                static (p, v) => p with { InvestmentIncomeBe = v }),
            f.Amount(
                "investment_income_ch",
                "Steuerbare Vermögenserträge beim Bund; Erträge aus Beteiligungen mit Teilbesteuerung nur im steuerbaren Umfang",
                static p => p.InvestmentIncomeCh,
                static (p, v) => p with { InvestmentIncomeCh = v }),
            f.Amount(
                "insurance_premiums",
                "Prämien im Steuerjahr für Krankenkasse sowie private Unfall- und Invalidenversicherung, vor Abzug der "
                + "Prämienverbilligung",
                static p => p.InsurancePremiums,
                static (p, v) => p with { InsurancePremiums = v }),
            f.YesNo(
                "premium_reduction",
                "Prämienverbilligung erhalten",
                static p => p.PremiumReduction,
                static (p, v) => p with { PremiumReduction = v }),
            f.Amount(
                "premium_reduction_amount",
                "Erhaltene Prämienverbilligung",
                static p => p.PremiumReductionAmount,
                static (p, v) => p with { PremiumReductionAmount = v }),
            f.Amount(
                "pillar_3b_premiums",
                "Prämien und Beiträge im Steuerjahr für Lebens- und Rentenversicherungen der Säule 3b",
                static p => p.Pillar3bPremiums,
                static (p, v) => p with { Pillar3bPremiums = v }),
            f.Amount(
                "savings_interest",
                "Zinsen aus Sparkapitalien: Bankkonten, Obligationen, Kassenscheine, private Darlehen",
                static p => p.SavingsInterest,
                static (p, v) => p with { SavingsInterest = v }),
            f.YesNo(
                "medical_costs",
                "Selbst getragene Krankheits- und Unfallkosten, im Steuerjahr in Rechnung gestellt: für die steuerpflichtigen "
                + "Personen, Kinder mit Kinderabzug und unterstützte Personen",
                static p => p.MedicalCosts,
                static (p, v) => p with { MedicalCosts = v }),
            f.Amount(
                "medical_costs_amount",
                "Krankheits- und Unfallkosten nach Abzug der Leistungen von Krankenkasse und anderen; mit den Mehrkosten einer "
                + "ärztlich angeordneten Diät ausser bei Zöliakie, ohne behinderungsbedingte Kosten und ohne Heimkosten",
                static p => p.MedicalCostsAmount,
                static (p, v) => p with { MedicalCostsAmount = v }),
            f.YesNo(
                "nanny",
                "Nanny oder Au-pair für die Betreuung der Kinder",
                static p => p.Nanny,
                static (p, v) => p with { Nanny = v }),
            f.Amount(
                "nanny_net_wage",
                "Nettolohn der Nanny bzw. des Au-pairs (Lohnausweis, Ziffer 11)",
                static p => p.NannyNetWage,
                static (p, v) => p with { NannyNetWage = v }),
            f.YesNo(
                "donations",
                "Vergabungen an Institutionen mit Sitz in der Schweiz, die wegen öffentlicher oder gemeinnütziger Zwecke "
                + "steuerbefreit sind, oder an Bund, Kantone, Gemeinden und ihre Anstalten",
                static p => p.Donations,
                static (p, v) => p with { Donations = v }),
            f.Amount(
                "donations_amount",
                "Vergabungen im Steuerjahr zusammen",
                static p => p.DonationsAmount,
                static (p, v) => p with { DonationsAmount = v }),
            f.YesNo(
                "debt_interest",
                "Private Schuldzinsen, z. B. Hypothekar-, Kredit-, Kontokorrent- und Verzugszinsen; ohne Leasingzinsen und ohne "
                + "Zinsen der selbständigen Erwerbstätigkeit",
                static p => p.DebtInterest,
                static (p, v) => p with { DebtInterest = v }),
            f.Amount(
                "debt_interest_amount",
                "Private Schuldzinsen, die im Steuerjahr fällig wurden",
                static p => p.DebtInterestAmount,
                static (p, v) => p with { DebtInterestAmount = v }),
            f.YesNo(
                "real_estate",
                "Besitzt privat ein Haus, eine Wohnung oder ein anderes Grundstück, auch ausserhalb des Kantons Bern; ohne "
                + "Grundstücke im Geschäftsvermögen",
                static p => p.RealEstate,
                static (p, v) => p with { RealEstate = v }),
        ];
    }
}
