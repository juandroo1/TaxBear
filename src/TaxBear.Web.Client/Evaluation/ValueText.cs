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
