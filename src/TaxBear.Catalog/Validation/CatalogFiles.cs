using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

using TaxBear.Catalog.Schemas;
using TaxBear.Catalog.Yaml;

namespace TaxBear.Catalog.Validation;

/// <summary>Sammelt die Fehler aller Steuerjahre.</summary>
internal sealed class IssueCollector
{
    private readonly List<CatalogIssue> issues = [];

    public IReadOnlyList<CatalogIssue> Issues => issues;

    public void Add(CatalogIssue issue) => issues.Add(issue);

    /// <summary>Fehler ohne Stelle in einer Datei, z. B. eine fehlende Datei.</summary>
    public void Add(CatalogIssueCode code, string file, string message) =>
        issues.Add(new CatalogIssue(code, file, 0, 0, string.Empty, message));
}

/// <summary>Eine gelesene Katalogdatei. <see cref="Document"/> ist <c>null</c>, wenn Syntax oder Schema nicht stimmen.</summary>
internal sealed class CatalogFile<T>(string path, YamlJsonDocument? yaml, T? document)
    where T : class
{
    /// <summary>Pfad relativ zum Katalogordner, z. B. <c>2026/parameters.be.yaml</c>.</summary>
    public string Path { get; } = path;

    public YamlJsonDocument? Yaml { get; } = yaml;

    public T? Document { get; } = document;

    public CatalogIssue Issue(CatalogIssueCode code, string pointer, string message)
    {
        var position = Yaml?.PositionOf(pointer) ?? new YamlPosition(0, 0);
        return new CatalogIssue(code, Path, position.Line, position.Column, pointer, message);
    }

    /// <summary>Eintrag als JSON, wie er in der Datei steht, z. B. für den Fingerprint.</summary>
    public JsonObject? Entry(string arrayName, int index) =>
        Yaml?.Root is JsonObject root && root[arrayName] is JsonArray list && index < list.Count
            ? list[index] as JsonObject
            : null;

    public static string Pointer(params object[] segments) =>
        string.Concat(segments.Select(segment =>
            "/" + YamlJsonReader.EscapePointerSegment(Convert.ToString(segment, CultureInfo.InvariantCulture) ?? string.Empty)));
}

/// <summary>Liest eine Katalogdatei: YAML, dann Schema, dann das Modell.</summary>
internal static class CatalogFileReader
{
    public static CatalogFile<T>? Read<T>(
        string catalogDirectory,
        string relativePath,
        string schemaName,
        JsonTypeInfo<T> typeInfo,
        IssueCollector issues)
        where T : class
    {
        var path = Path.Combine(catalogDirectory, relativePath);
        if (!File.Exists(path))
        {
            return null;
        }

        YamlJsonDocument yaml;
        try
        {
            yaml = YamlJsonReader.Read(File.ReadAllText(path));
        }
        catch (YamlFormatException exception)
        {
            issues.Add(new CatalogIssue(
                CatalogIssueCode.Syntax, relativePath, exception.Position.Line, exception.Position.Column, string.Empty, exception.Message));
            return new CatalogFile<T>(relativePath, null, null);
        }

        var file = new CatalogFile<T>(relativePath, yaml, null);
        var errors = CatalogSchemas.Shared.Validate(schemaName, yaml.Root);
        foreach (var error in errors)
        {
            issues.Add(file.Issue(CatalogIssueCode.Schema, error.Pointer, error.Message));
        }

        if (errors.Count > 0)
        {
            return file;
        }

        try
        {
            return new CatalogFile<T>(relativePath, yaml, yaml.Root.Deserialize(typeInfo));
        }
        catch (JsonException exception)
        {
            // Nur möglich, wenn Schema und Modell nicht zusammenpassen; ein Test prüft das für alle Schemas.
            issues.Add(file.Issue(CatalogIssueCode.Schema, string.Empty, $"Die Datei passt zum Schema, aber nicht zum Modell des Laders: {exception.Message}"));
            return file;
        }
    }
}
