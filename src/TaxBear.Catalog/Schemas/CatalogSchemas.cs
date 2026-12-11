using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using LateApexEarlySpeed.Json.Schema;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Keywords;

namespace TaxBear.Catalog.Schemas;

/// <summary>Schemafehler mit JSON-Pointer auf die Stelle in der Datei und deutscher Meldung.</summary>
internal sealed record SchemaError(string Pointer, string Message);

/// <summary>
/// Die JSON-Schemas aus <c>catalog/schemas</c> (Draft 7), eingebettet in die Assembly. Geprüft wird mit
/// LateApexEarlySpeed.Json.Schema. Die Bibliothek erkennt gültig und ungültig richtig, listet aber auch Fehler aus Zweigen,
/// die nicht zählen; die Schemas verwenden deshalb weder anyOf noch oneOf noch not, und Fehler unter <c>if</c> fallen
/// weg (plan.md, Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal sealed partial class CatalogSchemas
{
    public const string Common = "common";
    public const string Catalog = "catalog";
    public const string Sources = "sources";
    public const string Parameters = "parameters";
    public const string Deductions = "deductions";
    public const string Questions = "questions";

    /// <summary>Basis für die <c>$id</c> der Schemas. Die Dateien selbst haben keine, damit Editoren die Verweise lokal auflösen.</summary>
    private const string BaseUri = "https://schemas.taxbear.invalid/";

    private const string ResourcePrefix = "TaxBear.Catalog.Schemas.";

    public static readonly IReadOnlyList<string> Names = [Common, Catalog, Sources, Parameters, Deductions, Questions];

    private static readonly Lazy<CatalogSchemas> Instance = new(Create);

    private readonly Dictionary<string, JsonNode> documents;
    private readonly Dictionary<string, JsonValidator> validators;

    private CatalogSchemas(Dictionary<string, JsonNode> documents, Dictionary<string, JsonValidator> validators)
    {
        this.documents = documents;
        this.validators = validators;
    }

    public static CatalogSchemas Shared => Instance.Value;

    public static string FileName(string name) => $"{name}.schema.json";

    /// <summary>Text eines eingebetteten Schemas, unverändert.</summary>
    public static string ReadEmbedded(string name)
    {
        using var stream = typeof(CatalogSchemas).Assembly.GetManifestResourceStream(ResourcePrefix + FileName(name))
            ?? throw new InvalidOperationException($"Schema {FileName(name)} fehlt in der Assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>Prüft eine Datei gegen ihr Schema. Leer heisst gültig.</summary>
    public IReadOnlyList<SchemaError> Validate(string name, JsonNode? instance)
    {
        var json = instance?.ToJsonString() ?? "null";
        var result = validators[name].Validate(json, new JsonSchemaOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid)
        {
            return [];
        }

        var errors = result.ValidationErrors
            .Where(error => !IsUnderIf(error.RelativeKeywordLocation?.ToString() ?? string.Empty))
            .Select(error => new SchemaError(error.InstanceLocation?.ToString() ?? string.Empty, Translate(error, instance)))
            .Distinct()
            .ToList();

        return errors.Count > 0
            ? errors
            : [new SchemaError(string.Empty, "Die Datei entspricht nicht dem Schema.")];
    }

    private static CatalogSchemas Create()
    {
        var documents = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        foreach (var name in Names)
        {
            var node = JsonNode.Parse(ReadEmbedded(name)) ?? throw new InvalidOperationException($"Schema {name} ist leer.");
            node["$id"] = BaseUri + FileName(name);
            documents[BaseUri + FileName(name)] = node;
        }

        var options = new JsonValidatorOptions { DefaultDialect = DialectKind.Draft7 };
        var common = documents[BaseUri + FileName(Common)].ToJsonString();
        var validators = new Dictionary<string, JsonValidator>(StringComparer.Ordinal);
        foreach (var name in Names.Where(name => name != Common))
        {
            var validator = new JsonValidator(documents[BaseUri + FileName(name)].ToJsonString(), options);
            validator.AddExternalDocument(common, new Uri(BaseUri + FileName(Common)), options);
            validators[name] = validator;
        }

        return new CatalogSchemas(documents, validators);
    }

    private static string Entries(JsonNode? limit) =>
        limit?.ToJsonString() == "1" ? "einen Eintrag" : $"{limit?.ToJsonString()} Einträge";

    /// <summary>Fehler aus der Bedingung eines <c>if</c> zählen nicht; die Bibliothek listet sie trotzdem.</summary>
    internal static bool IsUnderIf(string keywordLocation) =>
        keywordLocation.Contains("/if/", StringComparison.Ordinal) || keywordLocation.EndsWith("/if", StringComparison.Ordinal);

    private string Translate(ValidationError error, JsonNode? instance)
    {
        var pointer = error.InstanceLocation?.ToString() ?? string.Empty;
        var keywordLocation = error.RelativeKeywordLocation?.ToString() ?? string.Empty;
        var keyword = keywordLocation[(keywordLocation.LastIndexOf('/') + 1)..];
        var schema = SchemaNodeOf(error.SubSchemaRefFullUri?.ToString(), keywordLocation);
        var value = Describe(Find(instance, pointer));

        return error.ResultCode switch
        {
            ResultCode.InvalidTokenKind =>
                $"Falscher Typ: erwartet {ExpectedTypes(schema)}, gefunden {TypeName(Find(instance, pointer))}.",
            ResultCode.NotFoundInAllowedList =>
                $"Der Wert {value} ist nicht erlaubt. Erlaubt: {AllowedValues(schema)}.",
            ResultCode.RegexNotMatch =>
                $"Der Wert {value} hat nicht die erwartete Form: {Description(keywordLocation, error.SubSchemaRefFullUri?.ToString()) ?? schema?.ToJsonString()}.",
            ResultCode.NotFoundRequiredProperty =>
                $"Das Pflichtfeld «{RequiredProperty().Match(error.ErrorMessage).Groups["name"].Value}» fehlt.",
            ResultCode.AlwaysFailedJsonSchema when keyword == "additionalProperties" =>
                $"Das Feld «{UnescapePointerSegment(pointer[(pointer.LastIndexOf('/') + 1)..])}» ist hier nicht vorgesehen.",
            ResultCode.NumberOutOfRange when keyword == "minimum" =>
                $"Die Zahl {value} ist kleiner als {schema?.ToJsonString()}.",
            ResultCode.NumberOutOfRange when keyword == "maximum" =>
                $"Die Zahl {value} ist grösser als {schema?.ToJsonString()}.",
            ResultCode.UnexpectedValue =>
                $"Der Wert muss {Describe(schema)} sein, nicht {value}.",
            ResultCode.DuplicatedArrayItems =>
                "Die Liste enthält einen Eintrag mehrfach.",
            ResultCode.ArrayLengthOutOfRange when keyword == "minItems" =>
                $"Die Liste braucht mindestens {Entries(schema)}.",
            ResultCode.ArrayLengthOutOfRange when keyword == "maxItems" =>
                $"Die Liste darf höchstens {Entries(schema)} haben.",
            ResultCode.StringLengthOutOfRange when keyword == "minLength" =>
                "Der Text darf nicht leer sein.",
            ResultCode.PropertiesOutOfRange when keyword is "minProperties" or "maxProperties" =>
                PropertiesMessage(keyword, schema, Description(keywordLocation, error.SubSchemaRefFullUri?.ToString())),
            _ => $"Schemafehler ({error.Keyword}): {error.ErrorMessage}",
        };
    }

    private static string PropertiesMessage(string keyword, JsonNode? limit, string? description) =>
        description is not null
            ? $"{description}."
            : keyword == "minProperties"
                ? $"Hier braucht es mindestens {Fields(limit)}."
                : $"Hier sind höchstens {Fields(limit)} erlaubt.";

    private static string Fields(JsonNode? limit) =>
        limit?.ToJsonString() == "1" ? "ein Feld" : $"{limit?.ToJsonString()} Felder";

    /// <summary>Schemaknoten des Schlüsselworts: Unterschema aus dem letzten <c>$ref</c>, dann der restliche Pfad.</summary>
    private JsonNode? SchemaNodeOf(string? subSchemaUri, string keywordLocation)
    {
        if (subSchemaUri is null)
        {
            return null;
        }

        var hash = subSchemaUri.IndexOf('#', StringComparison.Ordinal);
        var documentUri = hash < 0 ? subSchemaUri : subSchemaUri[..hash];
        var fragment = hash < 0 ? string.Empty : Uri.UnescapeDataString(subSchemaUri[(hash + 1)..]);
        var lastReference = keywordLocation.LastIndexOf("/$ref", StringComparison.Ordinal);
        var rest = lastReference < 0 ? keywordLocation : keywordLocation[(lastReference + "/$ref".Length)..];

        return documents.TryGetValue(documentUri, out var document) ? Find(Find(document, fragment), rest) : null;
    }

    /// <summary>Beschreibung des Schemas, zu dem das Schlüsselwort gehört.</summary>
    private string? Description(string keywordLocation, string? subSchemaUri)
    {
        var parent = keywordLocation[..keywordLocation.LastIndexOf('/')];
        return SchemaNodeOf(subSchemaUri, parent) is JsonObject owner && owner["description"] is JsonValue text
            ? text.GetValue<string>()
            : null;
    }

    private static JsonNode? Find(JsonNode? node, string pointer)
    {
        if (pointer.Length == 0)
        {
            return node;
        }

        foreach (var raw in pointer.TrimStart('/').Split('/'))
        {
            var segment = UnescapePointerSegment(raw);
            node = node switch
            {
                JsonObject map => map[segment],
                JsonArray list when int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var index)
                    && index < list.Count => list[index],
                _ => null,
            };
        }

        return node;
    }

    private static string UnescapePointerSegment(string segment) =>
        segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);

    private static string AllowedValues(JsonNode? allowed) =>
        allowed is JsonArray values ? string.Join(", ", values.Select(Describe)) : "siehe Schema";

    private static string ExpectedTypes(JsonNode? type) => type switch
    {
        JsonValue single => TypeLabel(single.GetValue<string>()),
        JsonArray several => string.Join(" oder ", several.Select(item => TypeLabel(item!.GetValue<string>()))),
        _ => "siehe Schema",
    };

    private static string TypeLabel(string type) => type switch
    {
        "string" => "Text",
        "number" => "Zahl",
        "integer" => "ganze Zahl",
        "boolean" => "true oder false",
        "object" => "Felder",
        "array" => "Liste",
        "null" => "leer",
        _ => type,
    };

    private static string TypeName(JsonNode? node) => node?.GetValueKind() switch
    {
        null or JsonValueKind.Null => "leer",
        JsonValueKind.String => "Text",
        JsonValueKind.Number => "Zahl",
        JsonValueKind.True or JsonValueKind.False => "true oder false",
        JsonValueKind.Object => "Felder",
        JsonValueKind.Array => "Liste",
        _ => "unbekannt",
    };

    private static string Describe(JsonNode? node) => node?.GetValueKind() switch
    {
        null or JsonValueKind.Null => "leer",
        JsonValueKind.String => $"«{node.GetValue<string>()}»",
        JsonValueKind.Object => "mit Feldern",
        JsonValueKind.Array => "als Liste",
        _ => node.ToJsonString(),
    };

    [GeneratedRegex("required property '(?<name>[^']*)'")]
    private static partial Regex RequiredProperty();
}
