using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Ein eingetragener Betrag des Abzugs, mit dem die Zeile keinen abziehbaren Betrag zeigt (Task 6.4d; Entscheidungsprotokoll
/// vom 2026-12-22): <see cref="Amounts"/> sind die eigenen Beträge des Abzugs, z. B. die Spenden, nicht Angaben zum
/// Einkommen; <see cref="Missing"/> die Antworten, die für die Berechnung fehlen. Ohne fehlende Antwort rechnet TaxBear in
/// diesem Fall nicht, z. B. bei Teilzeit.
/// </summary>
public sealed record PendingAmount(IReadOnlyList<decimal> Amounts, IReadOnlyList<OpenAnswer> Missing)
{
    /// <summary>Die Felder, die eine Regel als fehlend melden kann; zu jedem hat die App eine kurze Bezeichnung.</summary>
    public static IReadOnlyList<string> Fields { get; } =
    [
        "household.net_income_be",
        "household.net_income_ch",
        "household.investment_income_be",
        "household.investment_income_ch",
        "household.insurance_premiums",
        "household.premium_reduction",
        "household.premium_reduction_amount",
        "household.pillar_3b_premiums",
        "household.savings_interest",
        "household.nanny",
        "household.nanny_net_wage",
        "person.net_wage",
        "person.self_employment_income",
        "person.workdays",
        "person.public_transport_costs",
        "person.vehicle_distance",
        "person.higher_vehicle_costs_amount",
        "person.other_professional_costs",
        "person.association_fees",
        "person.association_fees_amount",
        "person.weekly_stay_rent",
        "person.weekly_stay_travel_costs",
        "person.disability_costs_amount",
        "person.nursing_home_costs",
        "child.disability_costs_amount",
        "child.childcare",
        "child.childcare_amount",
        "child.holiday_care",
        "child.holiday_care_amount",
        "child.holiday_care_weeks",
        "child.holiday_care_days",
    ];

    /// <summary><c>null</c> ohne eingetragenen Betrag; von <paramref name="missing"/> zählen die Einträge, deren Bedingung gilt.</summary>
    internal static PendingAmount? Of(IEnumerable<Answer<decimal>> amounts, params IEnumerable<(bool IsMissing, string Field, Scope Scope)> missing)
    {
        var given = amounts.Where(amount => amount.IsAnswered).Select(amount => amount.Value).ToList();
        return given.Count == 0
            ? null
            : new PendingAmount(given, [.. missing.Where(entry => entry.IsMissing).Select(entry => new OpenAnswer(entry.Field, entry.Scope)).Distinct()]);
    }
}
