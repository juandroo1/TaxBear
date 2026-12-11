using System.Globalization;

namespace TaxBear.Domain.Parameters;

/// <summary>Tag und Monat ohne Jahr (Einheit <c>month_day</c>), im Katalog als <c>--MM-TT</c> geschrieben.</summary>
public readonly record struct MonthDay
{
    public MonthDay(int month, int day)
    {
        // Ein Schaltjahr, damit der 29. Februar gültig ist
        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(2000, month))
        {
            throw new ArgumentOutOfRangeException(nameof(day), $"--{month:00}-{day:00} ist kein Tag im Jahr.");
        }

        Month = month;
        Day = day;
    }

    public int Month { get; }

    public int Day { get; }

    public static bool TryParse(string? text, out MonthDay value)
    {
        value = default;
        if (text is not { Length: 7 } || !text.StartsWith("--", StringComparison.Ordinal) || text[4] != '-'
            || !int.TryParse(text.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || !int.TryParse(text.AsSpan(5, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var day)
            || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(2000, month))
        {
            return false;
        }

        value = new MonthDay(month, day);
        return true;
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"--{Month:00}-{Day:00}");
}
