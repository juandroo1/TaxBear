using System.Text.RegularExpressions;

using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Evaluation;

/// <summary>
/// Wert zur Anzeige: eine Zahl mit Einheit (Prozent als Zahl in Prozent, 3 = 3 %) oder Tag und Monat. Ohne Einheit ist er
/// eine reine Zahl, z. B. eine Distanz in km im Berechnungsweg.
/// </summary>
public readonly record struct DisplayValue(decimal? Number, MonthDay? Date, Unit? Unit)
{
    public static DisplayValue Of(TaxParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        return new DisplayValue(parameter.Number, parameter.Date, parameter.Unit);
    }

    public static DisplayValue Of(Rules.CalculationValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new DisplayValue(value.Value, null, value.Unit);
    }
}

/// <summary>Art eines Stücks Text zur Anzeige.</summary>
public enum SegmentKind
{
    /// <summary>Wörtlicher Text.</summary>
    Text,

    /// <summary>Wert aus einem Parameter oder aus dem Berechnungsweg.</summary>
    Value,

    /// <summary>Der Platzhalter hat keinen Wert; das kommt nur im Entwicklungsmodus vor (Entscheidungsprotokoll vom 2026-12-14, Task 4.1).</summary>
    Missing,
}

/// <summary>Ein Stück eines Textes zur Anzeige.</summary>
public readonly record struct TextSegment(SegmentKind Kind, string Text, DisplayValue Value)
{
    public static TextSegment Literal(string text) => new(SegmentKind.Text, text, default);

    public static TextSegment Of(DisplayValue value) => new(SegmentKind.Value, string.Empty, value);

    public static TextSegment Missing { get; } = new(SegmentKind.Missing, string.Empty, default);
}

/// <summary>Text aus dem Katalog mit eingesetzten Werten; die Schreibweise der Werte bestimmt die Anzeige.</summary>
public sealed class ResolvedText : IEquatable<ResolvedText>
{
    public ResolvedText(IReadOnlyList<TextSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        Segments = segments;
    }

    public IReadOnlyList<TextSegment> Segments { get; }

    /// <summary>Gleich, wenn Text und Werte Stück für Stück übereinstimmen, also gleich angezeigt werden.</summary>
    public bool Equals(ResolvedText? other) => other is not null && Segments.SequenceEqual(other.Segments);

    public override bool Equals(object? obj) => Equals(obj as ResolvedText);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var segment in Segments)
        {
            hash.Add(segment);
        }

        return hash.ToHashCode();
    }
}

/// <summary>
/// Platzhalter in Texten des Katalogs (plan.md, Abschnitt 3, «Parameter»): <c>{be:schluessel}</c> nennt einen Parameter,
/// <c>{name}</c> einen Wert aus dem Berechnungsweg einer Regel (Entscheidungsprotokoll vom 2026-12-12, Task 2.3).
/// </summary>
public static partial class TextTemplate
{
    /// <summary>Die Parameter, die ein Text als Platzhalter nennt, in ihrer Reihenfolge.</summary>
    public static IEnumerable<ParameterRef> Parameters(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (Match match in Placeholder().Matches(text))
        {
            if (match.Groups["jurisdiction"].Success && ParameterRef.TryParse(match.Value[1..^1], out var reference))
            {
                yield return reference;
            }
        }
    }

    /// <summary>
    /// Setzt die Werte ein: Parameter aus dem Steuerjahr, Namen aus dem Berechnungsweg einer Regel. Ein Platzhalter ohne Wert
    /// bleibt als fehlender Wert stehen.
    /// </summary>
    public static ResolvedText Resolve(string text, TaxYearParameters parameters, IReadOnlyList<Rules.CalculationValue>? values = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(parameters);
        var segments = new List<TextSegment>();
        var position = 0;
        foreach (Match match in Placeholder().Matches(text))
        {
            if (match.Index > position)
            {
                segments.Add(TextSegment.Literal(text[position..match.Index]));
            }

            DisplayValue? value = match.Groups["jurisdiction"].Success
                ? ParameterRef.TryParse(match.Value[1..^1], out var reference) && parameters.Find(reference) is { HasValue: true } parameter
                    ? DisplayValue.Of(parameter)
                    : null
                : values?.FirstOrDefault(entry => entry.Name == match.Groups["key"].Value) is { } entry
                    ? DisplayValue.Of(entry)
                    : null;
            segments.Add(value is { } found ? TextSegment.Of(found) : TextSegment.Missing);
            position = match.Index + match.Length;
        }

        if (position < text.Length)
        {
            segments.Add(TextSegment.Literal(text[position..]));
        }

        return new ResolvedText(segments);
    }

    // Wie in TaxBear.Catalog: {be:schluessel.teil} für Parameter, {name} für Werte des Berechnungswegs
    [GeneratedRegex("\\{(?:(?<jurisdiction>[a-z]{2}):)?(?<key>[a-z0-9_.]+)\\}")]
    private static partial Regex Placeholder();
}
