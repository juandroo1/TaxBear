using System.Text;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Liste aller Felder des Antwortmodells in <c>tests/cases/README.md</c>, erzeugt aus dem Register zwischen zwei Markern.
/// Ein Test hält sie mit dem Register gleich (Entscheidungsprotokoll vom 2026-12-11); der Text davor und danach bleibt von Hand.
/// </summary>
internal static class CaseFieldList
{
    public const string RelativePath = "tests/cases/README.md";

    public const string Start = "<!-- Feldliste: erzeugt aus dem Antwortmodell (AnswerModel), nicht von Hand ändern. -->";

    public const string End = "<!-- Ende der Feldliste -->";

    private static readonly (ScopeKind Kind, string Title)[] Parts =
    [
        (ScopeKind.Household, "Haushalt"),
        (ScopeKind.Person, "Person"),
        (ScopeKind.Child, "Kind"),
        (ScopeKind.SupportedPerson, "Unterstützte Person"),
    ];

    /// <summary>Der Text zwischen den Markern, ohne die Marker.</summary>
    public static string Generate()
    {
        var text = new StringBuilder();
        foreach (var (kind, title) in Parts)
        {
            var fields = AnswerModel.FieldsOf(kind);
            text.Append('\n')
                .Append($"### {title} (`{ScopeKinds.Names.NameOf(kind)}`, {fields.Count} Felder)\n")
                .Append('\n')
                .Append("| Feld | Art | Werte bzw. Einheit und Grenzen | Beschreibung |\n")
                .Append("|---|---|---|---|\n");
            foreach (var field in fields)
            {
                text.Append($"| `{field.Name}` | {Kind(field)} | {Values(field)} | {Cell(field.Description)} |\n");
            }
        }

        return text.Append('\n').ToString();
    }

    /// <summary>Die README mit der erzeugten Liste zwischen den Markern; <c>null</c>, wenn ein Marker fehlt.</summary>
    public static string? Update(string readme)
    {
        var start = readme.IndexOf(Start, StringComparison.Ordinal);
        var end = readme.IndexOf(End, StringComparison.Ordinal);
        if (start < 0 || end < start)
        {
            return null;
        }

        start += Start.Length;
        return string.Concat(readme.AsSpan(0, start), "\n", Generate(), readme.AsSpan(end));
    }

    private static string Kind(FieldDefinition field) =>
        field.IsDerived ? $"{FieldKinds.Names.NameOf(field.Kind)}, berechnet" : FieldKinds.Names.NameOf(field.Kind);

    private static string Values(FieldDefinition field)
    {
        if (field.Kind is FieldKind.Choice or FieldKind.MultiChoice)
        {
            var values = string.Join(", ", field.Values.Select(value => $"`{value}`"));
            return field.MinValues > 0 ? $"{values}; mindestens {field.MinValues}" : values;
        }

        if (field.Kind == FieldKind.List)
        {
            var count = field.MaxItems is { } max ? $", {field.MinItems} bis {max}" : field.MinItems > 0 ? $", ab {field.MinItems}" : string.Empty;
            return $"Einträge von `{ScopeKinds.Names.NameOf(field.ItemKind!.Value)}`{count}";
        }

        if (field.IsDerived)
        {
            return $"{UnitName(field)}; aus {string.Join(", ", field.DependsOn.Select(path => $"`{path}`"))}";
        }

        if (!field.IsNumeric)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        if (field.Unit is not null)
        {
            parts.Add(UnitName(field));
        }

        if (field.Limits.Integer && field.Kind != FieldKind.Year)
        {
            parts.Add("ganze Zahl");
        }

        if (field.Limits.Range.Length > 0)
        {
            parts.Add(field.Limits.Range);
        }

        return string.Join(", ", parts);
    }

    private static string UnitName(FieldDefinition field) => field.Unit is { } unit ? $"`{Units.Names.NameOf(unit)}`" : string.Empty;

    private static string Cell(string text) => text.Replace("|", "\\|", StringComparison.Ordinal);
}
