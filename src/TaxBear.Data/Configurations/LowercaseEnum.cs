using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TaxBear.Data.Configurations;

/// <summary>Speichert Enum-Werte als kleingeschriebenen Text, z. B. <c>FeedbackKind.Missing</c> als <c>missing</c>.</summary>
internal static class LowercaseEnum
{
    public static ValueConverter<TEnum, string> Converter<TEnum>()
        where TEnum : struct, Enum =>
        new(value => ToText(value), text => Enum.Parse<TEnum>(text, ignoreCase: true));

    public static string ToText<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        value.ToString().ToLowerInvariant();

    /// <summary>SQL-Bedingung, die nur die Werte des Enums zulässt, z. B. <c>kind IN ('wrong', 'missing', 'other')</c>.</summary>
    public static string CheckSql<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"{column} IN ({string.Join(", ", Enum.GetValues<TEnum>().Select(value => $"'{ToText(value)}'"))})";
}
