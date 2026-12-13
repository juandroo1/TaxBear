using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules.Berufskosten;
using TaxBear.Domain.Rules.Vorsorge;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Erwerbseinkommen der Ehegatten für den Zweiverdienerabzug (Entscheidungsprotokoll vom 2026-12-12, Task 2.5): Nettolohn
/// aus Haupt- und Nebenerwerb, Einkommen aus selbständiger Erwerbstätigkeit und Erwerbsersatzeinkommen; das massgebende
/// Erwerbseinkommen zieht davon die Ergebnisse der Regeln derselben Person ab: Berufskosten und Säule 3a samt Einkauf,
/// beim Bund auch den Einkauf in die Pensionskasse. Fehlt eine Angabe, grenzt TaxBear die Beträge nur ein.
/// </summary>
internal sealed class EarnedIncome
{
    /// <summary>Erwerbstätigkeiten, die ein Erwerbseinkommen ergeben.</summary>
    public const Employment Work =
        Employment.EmployedMain | Employment.EmployedSide | Employment.SelfEmployedMain | Employment.SelfEmployedSide;

    private const Employment SelfEmployed = Employment.SelfEmployedMain | Employment.SelfEmployedSide;

    // Gewinnungskosten und Beiträge an die Säule 3a (StG Art. 38 Abs. 1 Bst. d bis f und Abs. 2; DBG Art. 33 Abs. 1 Bst. d
    // bis f und Abs. 2). Die Weiterbildung zählt nicht dazu (StG Art. 38 Abs. 1 Bst. n; DBG Art. 33 Abs. 1 Bst. j).
    private static readonly IDeductionRule[] CostRules =
    [
        new FahrkostenRule(),
        new AuswaertigeVerpflegungRule(),
        new WochenaufenthaltRule(),
        new UebrigeBerufskostenRule(),
        new BerufskostenNebenerwerbRule(),
        new Saeule3aRule(),
        new Saeule3aEinkaufRule(),
    ];

    private static readonly IDeductionRule BuyInRule = new PkEinkaufRule();

    private static readonly string[] OwnFields =
    [
        "household.persons",
        "household.children",
        "person.employment",
        "person.net_wage",
        "person.side_net_wage",
        "person.self_employment_income",
        "person.replacement_income",
        "person.replacement_income_amount",
        "person.pension_contributions",
        "person.pension_buy_in",
    ];

    private readonly TaxpayerProfile profile;
    private readonly IReadOnlyList<RuleEvaluation> costs;
    private readonly RuleEvaluation buyIns;

    private EarnedIncome(TaxpayerProfile profile, IReadOnlyList<RuleEvaluation> costs, RuleEvaluation buyIns)
    {
        this.profile = profile;
        this.costs = costs;
        this.buyIns = buyIns;
    }

    /// <summary>Die Eingaben dieses Bausteins und der Regeln, deren Ergebnisse er nutzt.</summary>
    public static IReadOnlyCollection<string> InputFields { get; } =
        [.. OwnFields.Concat(CostRules.SelectMany(rule => rule.InputFields)).Concat(BuyInRule.InputFields).Distinct()];

    public static EarnedIncome Of(TaxpayerProfile profile, TaxYearParameters parameters) =>
        new(profile, [.. CostRules.Select(rule => rule.Evaluate(profile, parameters))], BuyInRule.Evaluate(profile, parameters));

    /// <summary>Ist die Person erwerbstätig oder bezieht sie ein Erwerbsersatzeinkommen?</summary>
    public static bool? Earns(PersonAnswers person) =>
        Conditions.Or(Conditions.Includes(person.Employment, Work), Conditions.Holds(person.ReplacementIncome));

    /// <summary>Erwerbseinkommen der Person mit der Nummer <paramref name="index"/> (ab 0), vor allen Abzügen.</summary>
    public Interval Gross(int index) => OtherThanSelfEmployment(index).Plus(SelfEmployment(index));

    /// <summary>Nettolohn aus Haupt- und Nebenerwerb und Erwerbsersatzeinkommen.</summary>
    public Interval OtherThanSelfEmployment(int index)
    {
        var person = profile.Persons[index];
        return Wage(person.NetWage, Conditions.Includes(person.Employment, Employment.EmployedMain))
            .Plus(Wage(person.SideNetWage, Conditions.Includes(person.Employment, Employment.EmployedSide)))
            .Plus(Replacement(person));
    }

    /// <summary>
    /// Einkommen aus selbständiger Erwerbstätigkeit; ohne Angabe ganz offen, weil es auch ein Verlust sein kann. Kinder- und
    /// Familienzulagen Selbständiger kennt TaxBear nicht; hat der Haushalt Kinder, ist es deshalb nach oben offen.
    /// </summary>
    public Interval SelfEmployment(int index)
    {
        var person = profile.Persons[index];
        var selfEmployed = Conditions.Includes(person.Employment, SelfEmployed);
        var income = person.SelfEmploymentIncome.IsAnswered
            ? Interval.Exactly(person.SelfEmploymentIncome.Value)
            : selfEmployed == false ? Interval.Zero : Interval.Unbounded;

        return selfEmployed != false && profile.Children.Count > 0 ? income with { High = null } : income;
    }

    /// <summary>
    /// Berufskosten und Beiträge an die Säule 3a der Person bei der Steuerhoheit, nach den Ergebnissen der anderen Regeln.
    /// Beiträge an die 2. Säule ausserhalb des Lohnausweises rechnet TaxBear noch nicht; mit ihnen bleibt die Summe offen.
    /// </summary>
    public Interval Costs(int index, JurisdictionId jurisdiction)
    {
        var scope = Scope.Person(index + 1);
        var total = costs.Aggregate(Interval.Zero, (sum, evaluation) => sum.Plus(Deducted(evaluation, scope, jurisdiction)));
        return Conditions.YesOrUnknown(profile.Persons[index].PensionContributions) ? total.Plus(Interval.NonNegative) : total;
    }

    /// <summary>Einkauf in die Pensionskasse der Person bei der Steuerhoheit, nach dem Ergebnis der Regel dazu.</summary>
    public Interval BuyIn(int index, JurisdictionId jurisdiction) => Deducted(buyIns, Scope.Person(index + 1), jurisdiction);

    /// <summary>Hat sich die Person nach ihrer Antwort in die Pensionskasse eingekauft?</summary>
    public bool HasBuyIn(int index) => profile.Persons[index].PensionBuyIn.ValueOrNull == true;

    private static Interval Wage(Answer<decimal> wage, bool? employed) =>
        wage.IsAnswered ? Interval.Exactly(wage.Value) : employed == false ? Interval.Zero : Interval.NonNegative;

    private static Interval Replacement(PersonAnswers person)
    {
        var receives = Conditions.Holds(person.ReplacementIncome);
        if (receives == false)
        {
            return Interval.Zero;
        }

        var amount = person.ReplacementIncomeAmount;
        return !amount.IsAnswered ? Interval.NonNegative
            : receives == true ? Interval.Exactly(amount.Value)
            : Interval.UpTo(amount.Value);
    }

    /// <summary>
    /// Der Betrag, den eine andere Regel der Person abzieht: der abziehbare Betrag, ohne ihn bis zum Höchstbetrag. Gibt es
    /// den Abzug bei der Steuerhoheit nicht, ist es nichts; fehlt er im Katalog des Steuerjahrs, ist der Betrag offen.
    /// </summary>
    private static Interval Deducted(RuleEvaluation evaluation, Scope scope, JurisdictionId jurisdiction)
    {
        var line = evaluation.Lines.FirstOrDefault(line =>
            line.Jurisdiction == jurisdiction && line.Scope == scope && line.TaxKind == TaxKind.Income);
        if (line is null)
        {
            return evaluation.Lines.Any(line => line.Jurisdiction == jurisdiction && line.Status == Applicability.NotOffered)
                ? Interval.Zero
                : Interval.NonNegative;
        }

        return line.Status switch
        {
            Applicability.NotApplicable or Applicability.NotOffered => Interval.Zero,
            Applicability.NeedsCheck when line.Deductible is { } deductible => Interval.UpTo(deductible),
            _ when line.Deductible is { } deductible => Interval.Exactly(deductible),
            _ => Interval.UpTo(line.Limit),
        };
    }
}
