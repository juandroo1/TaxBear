using Microsoft.Extensions.Localization;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.Resources;

namespace TaxBear.Web.Client.Evaluation;

/// <summary>
/// Schreibweise der Werte in der Auswertung (Entscheidungsprotokoll vom 2026-12-14, Task 4.1): Beträge wie im Fragebogen,
/// Einheiten ausgeschrieben, Stichtag mit Monatsnamen, ein fehlender Wert als «[Wert fehlt]». Fest, nicht nach Kultur.
/// </summary>
public static class ValueText
{
    /// <summary>Text des Katalogs mit eingesetzten Werten.</summary>
    public static string Format(IStringLocalizer<Texts> texts, ResolvedText text)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(text);
        return string.Concat(text.Segments.Select(segment => segment.Kind switch
        {
            SegmentKind.Text => segment.Text,
            SegmentKind.Value => Format(texts, segment.Value),
            _ => texts["ValueMissing"].Value,
        }));
    }

    /// <summary>Ein Wert mit Einheit, z. B. «CHF 7'258», «3 Prozent», «5 Jahre» oder «30. Juni».</summary>
    public static string Format(IStringLocalizer<Texts> texts, DisplayValue value)
    {
        ArgumentNullException.ThrowIfNull(texts);
        if (value.Date is { } date)
        {
            return texts["MonthDay", date.Day, Month(texts, date.Month)].Value;
        }

        if (value.Number is not { } number)
        {
            return texts["ValueMissing"].Value;
        }

        var plain = NumberText.Format(number);
        return value.Unit switch
        {
            Unit.Chf => Amount(texts, number),
            Unit.ChfPerKm => texts["UnitChfPerKm", NumberText.Format(number, FieldKind.Amount)].Value,
            Unit.ChfPerDay => texts["UnitChfPerDay", NumberText.Format(number, FieldKind.Amount)].Value,
            Unit.ChfPerWeek => texts["UnitChfPerWeek", NumberText.Format(number, FieldKind.Amount)].Value,
            Unit.Percent => texts["UnitPercent", plain].Value,
            Unit.Years => number == 1 ? texts["UnitYear", plain].Value : texts["UnitYears", plain].Value,
            Unit.Days => number == 1 ? texts["UnitDay", plain].Value : texts["UnitDays", plain].Value,
            Unit.Hours => number == 1 ? texts["UnitHour", plain].Value : texts["UnitHours", plain].Value,
            Unit.MinutesPerDay => number == 1 ? texts["UnitMinutePerDay", plain].Value : texts["UnitMinutesPerDay", plain].Value,
            Unit.Decibel => texts["UnitDecibel", plain].Value,
            Unit.Degree => texts["UnitDegree", plain].Value,
            Unit.CalendarYear => NumberText.Format(number, FieldKind.Year),
            _ => plain,
        };
    }

    /// <summary>
    /// Datum mit Jahr, z. B. «15. Januar 2027», für den Stand der Daten auf Startseite und «So funktioniert TaxBear»
    /// (Task 5.1). Der Server nutzt die Monatsnamen des Clients, damit sie nur an einer Stelle stehen.
    /// </summary>
    public static string Date(IStringLocalizer<Texts> texts, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return texts["Date", date.Day, Month(texts, date.Month), date.Year].Value;
    }

    /// <summary>Betrag in CHF, z. B. «CHF 7'258» oder «CHF 1'234.50».</summary>
    public static string Amount(IStringLocalizer<Texts> texts, decimal value)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return texts["AmountValue", NumberText.Format(value, FieldKind.Amount)].Value;
    }

    /// <summary>«Kanton», «Bund» bzw. «Kanton und Bund» für eine Spalte.</summary>
    public static string Column(IStringLocalizer<Texts> texts, IReadOnlyList<JurisdictionId> jurisdictions)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(jurisdictions);
        return jurisdictions.Count > 1 ? texts["ColumnBoth"].Value
            : jurisdictions.Count == 1 && jurisdictions[0] == JurisdictionId.Ch ? texts["ColumnFederal"].Value
            : texts["ColumnCanton"].Value;
    }

    /// <summary>Eine Angabe mit Vermerk, z. B. «Nur Kanton: …» oder «Bund: …»; den einseitigen Vermerk zeigt <see cref="OneSidedNote"/>.</summary>
    public static string Statement(IStringLocalizer<Texts> texts, StatementNote note, IReadOnlyList<JurisdictionId> jurisdictions, ResolvedText text)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(jurisdictions);
        var value = Format(texts, text);
        var federal = jurisdictions.Count == 1 && jurisdictions[0] == JurisdictionId.Ch;
        return note switch
        {
            StatementNote.Only when jurisdictions.Count == 1 => federal ? texts["StatementOnlyFederal", value].Value : texts["StatementOnlyCanton", value].Value,
            StatementNote.Jurisdiction when jurisdictions.Count == 1 => federal ? texts["StatementFederal", value].Value : texts["StatementCanton", value].Value,
            _ => value,
        };
    }

    /// <summary>Titel einer Gruppe der Auswertung.</summary>
    public static string GroupTitle(IStringLocalizer<Texts> texts, ResultGroup group)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return group switch
        {
            ResultGroup.Likely => texts["GroupLikely"].Value,
            ResultGroup.NeedsCheck => texts["GroupNeedsCheck"].Value,
            ResultGroup.Automatic => texts["GroupAutomatic"].Value,
            _ => texts["GroupNextYear"].Value,
        };
    }

    /// <summary>Erklärung unter dem Titel einer Gruppe.</summary>
    public static string GroupText(IStringLocalizer<Texts> texts, ResultGroup group)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return group switch
        {
            ResultGroup.Likely => texts["GroupLikelyText"].Value,
            ResultGroup.NeedsCheck => texts["GroupNeedsCheckText"].Value,
            ResultGroup.Automatic => texts["GroupAutomaticText"].Value,
            _ => texts["GroupNextYearText"].Value,
        };
    }

    /// <summary>Status einer Spalte: «Wahrscheinlich möglich», «Bitte prüfen», «Automatisch» oder «Nicht erfüllt».</summary>
    public static string Status(IStringLocalizer<Texts> texts, Applicability status)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return status switch
        {
            Applicability.Likely => texts["StatusLikely"].Value,
            Applicability.NeedsCheck => texts["StatusNeedsCheck"].Value,
            Applicability.Automatic => texts["StatusAutomatic"].Value,
            _ => texts["StatusNotApplicable"].Value,
        };
    }

    /// <summary>
    /// Kurze Bezeichnung einer Angabe, die für eine Berechnung fehlt, z. B. «Reineinkommen beim Kanton» (Task 6.4d); zu jedem
    /// Feld aus <see cref="PendingAmount.Fields"/>, sonst <c>null</c>.
    /// </summary>
    public static string? Missing(IStringLocalizer<Texts> texts, string field)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return field switch
        {
            "household.net_income_be" => texts["MissingNetIncomeCanton"].Value,
            "household.net_income_ch" => texts["MissingNetIncomeFederal"].Value,
            "household.investment_income_be" => texts["MissingInvestmentIncomeCanton"].Value,
            "household.investment_income_ch" => texts["MissingInvestmentIncomeFederal"].Value,
            "household.insurance_premiums" => texts["MissingInsurancePremiums"].Value,
            "household.premium_reduction" or "household.premium_reduction_amount" => texts["MissingPremiumReduction"].Value,
            "household.pillar_3b_premiums" => texts["MissingThirdPillarPremiums"].Value,
            "household.savings_interest" => texts["MissingSavingsInterest"].Value,
            "household.nanny" => texts["MissingNanny"].Value,
            "household.nanny_net_wage" => texts["MissingNannyWage"].Value,
            "person.net_wage" => texts["MissingNetWage"].Value,
            "person.self_employment_income" => texts["MissingSelfEmploymentIncome"].Value,
            "person.workdays" => texts["MissingWorkdays"].Value,
            "person.public_transport_costs" => texts["MissingPublicTransportCosts"].Value,
            "person.vehicle_distance" => texts["MissingVehicleDistance"].Value,
            "person.higher_vehicle_costs_amount" => texts["MissingHigherVehicleCosts"].Value,
            "person.other_professional_costs" => texts["MissingOtherProfessionalCosts"].Value,
            "person.association_fees" or "person.association_fees_amount" => texts["MissingAssociationFees"].Value,
            "person.weekly_stay_rent" => texts["MissingWeeklyStayRent"].Value,
            "person.weekly_stay_travel_costs" => texts["MissingWeeklyStayTravelCosts"].Value,
            "person.disability_costs_amount" or "child.disability_costs_amount" => texts["MissingDisabilityCosts"].Value,
            "person.nursing_home_costs" => texts["MissingNursingHomeCosts"].Value,
            "child.childcare" => texts["MissingChildcare"].Value,
            "child.holiday_care" => texts["MissingHolidayCare"].Value,
            "child.childcare_amount" => texts["MissingChildcareCosts"].Value,
            "child.holiday_care_amount" => texts["MissingHolidayCareCosts"].Value,
            "child.holiday_care_weeks" => texts["MissingHolidayCareWeeks"].Value,
            "child.holiday_care_days" => texts["MissingHolidayCareDays"].Value,
            _ => null,
        };
    }

    /// <summary>«Anzahl Einträge» einer Gruppe in der Übersicht der Auswertung, z. B. «1 Eintrag» (Spec 002, Task 2.6).</summary>
    public static string Count(IStringLocalizer<Texts> texts, int count)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return count == 1 ? texts["GroupCountOne"].Value : texts["GroupCountMany", count].Value;
    }

    /// <summary>
    /// Steuerart einer Zeile, «Einkommen» oder «Vermögen»; nur wenn der Bezug eine Zeile für das Vermögen hat, sonst
    /// <c>null</c>. Karte und Kurzfassung nennen sie gleich.
    /// </summary>
    public static string? RowLabel(IStringLocalizer<Texts> texts, ScopeBlock scope, TaxKindRow row)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(row);
        if (!scope.Rows.Any(other => other.TaxKind == TaxKind.Wealth))
        {
            return null;
        }

        return row.TaxKind == TaxKind.Wealth ? texts["RowWealth"].Value : texts["RowIncome"].Value;
    }

    /// <summary>
    /// Zeile vor der Kurzfassung einer zugeklappten Karte (Spec 002, Task 2.6): Bezug und Steuerart so, wie die Karte sie
    /// nennt, z. B. «Kind 1, Einkommen», «Kind 1» oder «Vermögen»; ohne beides <c>null</c>.
    /// </summary>
    public static string? GlanceRow(IStringLocalizer<Texts> texts, ScopeBlock scope, TaxKindRow row, bool labelsPersons)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(scope);
        var person = UiText.ScopeLabel(texts, scope.Scope, labelsPersons);
        var kind = RowLabel(texts, scope, row);
        return person is not null && kind is not null ? texts["GlanceRow", person, kind].Value : person ?? kind;
    }

    /// <summary>
    /// Betrag einer Spalte in der Kurzfassung (Spec 002, Task 2.6): der abziehbare Betrag «CHF …», sonst der Höchstbetrag
    /// «bis CHF …». Ohne Betrag und bei «Nicht erfüllt» <c>null</c>; dann steht dort der Status.
    /// </summary>
    public static string? GlanceValue(IStringLocalizer<Texts> texts, ResultCell cell)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(cell);
        if (cell.Status == Applicability.NotApplicable)
        {
            return null;
        }

        if (cell.Deductible is { } deductible)
        {
            return Amount(texts, deductible);
        }

        return cell.Limit is { } limit ? texts["GlanceLimit", NumberText.Format(limit, FieldKind.Amount)].Value : null;
    }

    private static string Month(IStringLocalizer<Texts> texts, int month) => month switch
    {
        1 => texts["MonthJanuary"].Value,
        2 => texts["MonthFebruary"].Value,
        3 => texts["MonthMarch"].Value,
        4 => texts["MonthApril"].Value,
        5 => texts["MonthMay"].Value,
        6 => texts["MonthJune"].Value,
        7 => texts["MonthJuly"].Value,
        8 => texts["MonthAugust"].Value,
        9 => texts["MonthSeptember"].Value,
        10 => texts["MonthOctober"].Value,
        11 => texts["MonthNovember"].Value,
        _ => texts["MonthDecember"].Value,
    };

    /// <summary>«Steht nur in Quellen des Kantons.» bzw. «… des Bundes.» bei einseitigen Angaben, sonst nichts.</summary>
    public static string? OneSidedNote(IStringLocalizer<Texts> texts, StatementNote note, IReadOnlyList<JurisdictionId> jurisdictions)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(jurisdictions);
        if (note != StatementNote.OneSided || jurisdictions.Count != 1)
        {
            return null;
        }

        return jurisdictions[0] == JurisdictionId.Ch ? texts["OneSidedFederal"].Value : texts["OneSidedCanton"].Value;
    }

    /// <summary>Text für «Bitte prüfen», mit «Kanton:» bzw. «Bund:», wenn er nur eine Seite betrifft.</summary>
    public static string Message(IStringLocalizer<Texts> texts, MessageView message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return Statement(texts, message.Jurisdictions.Count == 0 ? StatementNote.None : StatementNote.Jurisdiction, message.Jurisdictions, message.Text);
    }

    /// <summary>Ein Tipp fürs nächste Jahr, mit Bezug, wenn die Auswertung Personen unterscheidet, z. B. «Person 1: …».</summary>
    public static string Tip(IStringLocalizer<Texts> texts, TipView tip, bool labelsPersons)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(tip);
        var text = Format(texts, tip.Text);
        return UiText.ScopeLabel(texts, tip.Scope, labelsPersons) is { } label ? texts["ScopedTitle", label, text].Value : text;
    }
}
