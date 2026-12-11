namespace TaxBear.Domain;

/// <summary>
/// Steuerhoheit aus dem Katalog: <c>be</c> für die Kantons- und Gemeindesteuern Kanton Bern, <c>ch</c> für die direkte
/// Bundessteuer (plan.md, Abschnitt 3, «Regeln»).
/// </summary>
public readonly record struct JurisdictionId
{
    public JurisdictionId(string value)
    {
        if (!IsValid(value))
        {
            throw new ArgumentException($"«{value}» ist keine Steuerhoheit; erwartet sind zwei Kleinbuchstaben wie be oder ch.", nameof(value));
        }

        Value = value;
    }

    /// <summary>Kantons- und Gemeindesteuern Kanton Bern.</summary>
    public static JurisdictionId Be { get; } = new("be");

    /// <summary>Direkte Bundessteuer.</summary>
    public static JurisdictionId Ch { get; } = new("ch");

    public string Value { get; }

    public static bool IsValid(string? value) =>
        value is { Length: 2 } && char.IsAsciiLetterLower(value[0]) && char.IsAsciiLetterLower(value[1]);

    public override string ToString() => Value;
}
