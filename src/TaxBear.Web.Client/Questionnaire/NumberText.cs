using System.Globalization;

using TaxBear.Domain.Answers;

namespace TaxBear.Web.Client.Questionnaire;

/// <summary>Warum eine Eingabe keine gültige Zahl ist; der Text dazu steht in den Ressourcen.</summary>
public enum NumberProblem
{
    None,
    Amount,
    Integer,
    Number,
    YearFormat,
    Range,
    Minimum,
    Maximum,
}

/// <summary>Ergebnis beim Lesen einer Eingabe: die Zahl oder das Problem; bei Grenzen auch Minimum und Maximum.</summary>
public readonly record struct NumberReading(decimal? Value, NumberProblem Problem, decimal? Minimum = null, decimal? Maximum = null)
{
    public bool IsValid => Problem == NumberProblem.None;
}

/// <summary>
/// Zahlen, Beträge und Jahre im Fragebogen lesen und anzeigen, in fester Schreibweise unabhängig von der Kultur
/// (CLAUDE.md, Code-Konventionen): Tausender mit Apostroph, Dezimalpunkt, z. B. 1'250.50. Beim Lesen sind auch
/// Leerzeichen und typografische Apostrophe als Tausender und das Komma als Dezimalzeichen erlaubt.
/// </summary>
public static class NumberText
{
    private const int AmountDecimals = 2;

    /// <summary>
    /// Liest die Eingabe für ein Feld: Betrag mit höchstens zwei Nachkommastellen, ganze Zahl, Jahr mit vier Ziffern oder
    /// Zahl. Die Grenzen sind die engeren aus Feld und Frage. Eine leere Eingabe ist kein Fall für diese Methode.
    /// </summary>
    public static NumberReading Read(string text, FieldDefinition field, decimal? questionMinimum = null, decimal? questionMaximum = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(field);

        var format = field.Kind switch
        {
            FieldKind.Amount => NumberProblem.Amount,
            FieldKind.Year => NumberProblem.YearFormat,
            _ when field.Limits.Integer => NumberProblem.Integer,
            _ => NumberProblem.Number,
        };

        var allowNegative = field.Limits.Minimum is null or < 0;
        if (Parse(text, allowNegative) is not { } value)
        {
            return new NumberReading(null, format);
        }

        if ((format == NumberProblem.Amount && Math.Round(value, AmountDecimals) != value)
            || (format is NumberProblem.Integer && !decimal.IsInteger(value))
            || (format == NumberProblem.YearFormat && !IsYear(text)))
        {
            return new NumberReading(null, format);
        }

        var minimum = Max(field.Limits.Minimum, questionMinimum);
        var maximum = Min(field.Limits.Maximum, questionMaximum);
        if ((minimum is { } low && value < low) || (maximum is { } high && value > high))
        {
            var problem = (minimum, maximum) switch
            {
                ({ }, { }) => NumberProblem.Range,
                ({ }, null) => NumberProblem.Minimum,
                _ => NumberProblem.Maximum,
            };
            return new NumberReading(null, problem, minimum, maximum);
        }

        return new NumberReading(value, NumberProblem.None);
    }

    /// <summary>Liest eine ganze Zahl von 0 bis zum Maximum, z. B. die Zahl der Kinder.</summary>
    public static NumberReading ReadCount(string text, int maximum)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Parse(text, allowNegative: false) is not { } value || !decimal.IsInteger(value))
        {
            return new NumberReading(null, NumberProblem.Integer);
        }

        return value > maximum ? new NumberReading(null, NumberProblem.Range, 0, maximum) : new NumberReading(value, NumberProblem.None);
    }

    /// <summary>Zahl zur Anzeige: Tausender mit Apostroph, Nachkommastellen nur, wenn es welche gibt (bei Beträgen zwei).</summary>
    public static string Format(decimal value, FieldKind kind = FieldKind.Number)
    {
        if (kind == FieldKind.Year)
        {
            return value.ToString("0", CultureInfo.InvariantCulture);
        }

        if (kind == FieldKind.Amount)
        {
            value = Math.Round(value, AmountDecimals, MidpointRounding.AwayFromZero);
        }

        var integer = decimal.Truncate(value);
        var text = Math.Abs(integer).ToString("#,0", Grouping);
        if (value != integer)
        {
            var fraction = Math.Abs(value - integer).ToString(kind == FieldKind.Amount ? "0.00" : "0.############", CultureInfo.InvariantCulture);
            text += fraction[1..];
        }

        return value < 0 ? "-" + text : text;
    }

    private static readonly NumberFormatInfo Grouping = new() { NumberGroupSeparator = "'", NumberDecimalSeparator = "." };

    private static decimal? Parse(string text, bool allowNegative)
    {
        var normalized = new System.Text.StringBuilder(text.Length);
        foreach (var character in text.Trim())
        {
            switch (character)
            {
                case ' ' or ' ' or ' ' or ' ' or '\'' or '’' or 'ʼ':
                    continue;
                case ',':
                    normalized.Append('.');
                    break;
                case '−':
                    normalized.Append('-');
                    break;
                default:
                    normalized.Append(character);
                    break;
            }
        }

        var candidate = normalized.ToString();
        var digits = candidate.StartsWith('-') ? candidate[1..] : candidate;
        if (digits.Length == 0
            || (candidate.StartsWith('-') && !allowNegative)
            || !char.IsAsciiDigit(digits[0])
            || !char.IsAsciiDigit(digits[^1])
            || digits.Count(character => character == '.') > 1
            || digits.Any(character => character != '.' && !char.IsAsciiDigit(character)))
        {
            return null;
        }

        return decimal.TryParse(candidate, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    private static bool IsYear(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length == 4 && trimmed.All(char.IsAsciiDigit);
    }

    private static decimal? Max(decimal? first, decimal? second) => (first, second) switch
    {
        ({ } a, { } b) => Math.Max(a, b),
        _ => first ?? second,
    };

    private static decimal? Min(decimal? first, decimal? second) => (first, second) switch
    {
        ({ } a, { } b) => Math.Min(a, b),
        _ => first ?? second,
    };
}
