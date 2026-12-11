using System.Text.RegularExpressions;

namespace TaxBear.Domain.Parameters;

/// <summary>Verweis auf einen Parameter: Steuerhoheit und Schlüssel, geschrieben <c>be:fahrkosten.max</c>.</summary>
public readonly partial record struct ParameterRef
{
    public ParameterRef(JurisdictionId jurisdiction, string key)
    {
        if (!IsValidKey(key))
        {
            throw new ArgumentException($"«{key}» ist kein Schlüssel eines Parameters.", nameof(key));
        }

        Jurisdiction = jurisdiction;
        Key = key;
    }

    public JurisdictionId Jurisdiction { get; }

    public string Key { get; }

    public static bool IsValidKey(string? key) => key is not null && KeyPattern().IsMatch(key);

    public static bool TryParse(string? text, out ParameterRef reference)
    {
        reference = default;
        var separator = text?.IndexOf(':', StringComparison.Ordinal) ?? -1;
        if (separator < 0 || !JurisdictionId.IsValid(text![..separator]) || !IsValidKey(text[(separator + 1)..]))
        {
            return false;
        }

        reference = new ParameterRef(new JurisdictionId(text[..separator]), text[(separator + 1)..]);
        return true;
    }

    public static ParameterRef Parse(string text) =>
        TryParse(text, out var reference)
            ? reference
            : throw new FormatException($"«{text}» ist kein Verweis auf einen Parameter; erwartet z. B. be:fahrkosten.max.");

    public override string ToString() => $"{Jurisdiction}:{Key}";

    // Wie parameter_key in catalog/schemas/common.schema.json
    [GeneratedRegex("^[a-z0-9]+(_[a-z0-9]+)*(\\.[a-z0-9]+(_[a-z0-9]+)*)+$")]
    private static partial Regex KeyPattern();
}
