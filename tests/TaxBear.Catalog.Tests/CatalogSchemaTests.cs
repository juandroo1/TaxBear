using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

using LateApexEarlySpeed.Json.Schema;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Keywords;

using TaxBear.Catalog.Model;
using TaxBear.Catalog.Schemas;
using TaxBear.Catalog.Yaml;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Die JSON-Schemas in <c>catalog/schemas</c>: nur Schlüsselwörter, deren Fehler die Bibliothek zuverlässig meldet,
/// dieselben Felder wie das Modell des Laders und Meldungen auf Deutsch (plan.md, Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
public sealed class CatalogSchemaTests
{
    /// <summary>Draft 7 ohne anyOf, oneOf, not und propertyNames: Deren Fehler meldet die Bibliothek nicht zuverlässig.</summary>
    private static readonly HashSet<string> AllowedKeywords = new(StringComparer.Ordinal)
    {
        "$schema", "$id", "$ref", "$comment", "title", "description", "type", "enum", "const", "properties",
        "patternProperties", "additionalProperties", "required", "items", "minItems", "maxItems", "uniqueItems",
        "minLength", "maxLength", "pattern", "minimum", "maximum", "exclusiveMinimum", "multipleOf", "minProperties",
        "maxProperties", "definitions", "if", "then", "else", "allOf", "default", "examples",
    };

    private const string ValidCatalog =
        """
        tax_year: 2099
        status: draft
        taxpayer_kind: natural_person
        jurisdictions: { be: { tax_kinds: [income] } }
        """;

    public static TheoryData<string> Schemas()
    {
        var names = new TheoryData<string>();
        foreach (var name in CatalogSchemas.Names)
        {
            names.Add(name);
        }

        return names;
    }

    [Theory]
    [MemberData(nameof(Schemas))]
    public void Schemas_use_only_keywords_with_reliable_errors(string name)
    {
        var problems = new List<string>();

        Walk(JsonNode.Parse(CatalogSchemas.ReadEmbedded(name)), "#", problems);

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// Jedes Feld der Schemas kennt das Modell und umgekehrt. Ein Feld nur im Schema würde der Lader ablehnen, eines nur
    /// im Modell bliebe immer leer.
    /// </summary>
    [Fact]
    public void Schemas_and_model_know_the_same_fields()
    {
        var schemaFields = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var name in CatalogSchemas.Names)
        {
            CollectSchemaFields(JsonNode.Parse(CatalogSchemas.ReadEmbedded(name)), schemaFields);
        }

        var modelFields = new SortedSet<string>(StringComparer.Ordinal);
        var seen = new HashSet<Type>();
        JsonTypeInfo[] documents =
        [
            CatalogJsonContext.Default.CatalogDocument,
            CatalogJsonContext.Default.SourceRegisterDocument,
            CatalogJsonContext.Default.ParametersDocument,
            CatalogJsonContext.Default.DeductionsDocument,
            CatalogJsonContext.Default.QuestionsDocument,
        ];
        foreach (var document in documents)
        {
            CollectModelFields(document, modelFields, seen);
        }

        Assert.Equal(schemaFields, modelFields);
    }

    [Theory]
    [InlineData("status: offen", "/status", "Der Wert «offen» ist nicht erlaubt. Erlaubt: «draft», «published».")]
    [InlineData("tax_year: \"2099\"", "/tax_year", "Falscher Typ: erwartet ganze Zahl, gefunden Text.")]
    [InlineData("tax_year: 1999", "/tax_year", "Die Zahl 1999 ist kleiner als 2000.")]
    [InlineData("taxpayer_kind: legal_person", "/taxpayer_kind", "Der Wert muss «natural_person» sein, nicht «legal_person».")]
    [InlineData("published_on: 11.12.2099", "/published_on", "Der Wert «11.12.2099» hat nicht die erwartete Form: Datum in der Form JJJJ-MM-TT.")]
    [InlineData("extra: 1", "/extra", "Das Feld «extra» ist hier nicht vorgesehen.")]
    [InlineData("jurisdictions: { BE: { tax_kinds: [income] } }", "/jurisdictions/BE", "Das Feld «BE» ist hier nicht vorgesehen.")]
    [InlineData("jurisdictions: { be: { tax_kinds: [] } }", "/jurisdictions/be/tax_kinds", "Die Liste braucht mindestens einen Eintrag.")]
    [InlineData("jurisdictions: { be: { tax_kinds: [income, income] } }", "/jurisdictions/be/tax_kinds", "Die Liste enthält einen Eintrag mehrfach.")]
    [InlineData("jurisdictions: { be: {} }", "/jurisdictions/be", "Das Pflichtfeld «tax_kinds» fehlt.")]
    public void Messages_are_in_german(string line, string pointer, string message)
    {
        var key = line[..line.IndexOf(':', StringComparison.Ordinal)];
        var lines = ValidCatalog.Split('\n').ToList();
        var index = lines.FindIndex(candidate => candidate.StartsWith(key + ":", StringComparison.Ordinal));
        if (index < 0)
        {
            lines.Add(line);
        }
        else
        {
            lines[index] = line;
        }

        var errors = CatalogSchemas.Shared.Validate(CatalogSchemas.Catalog, YamlJsonReader.Read(string.Join('\n', lines)).Root);

        Assert.Equal([new SchemaError(pointer, message)], errors);
    }

    [Fact]
    public void Missing_field_is_named()
    {
        var yaml = ValidCatalog.Replace("taxpayer_kind: natural_person\n", string.Empty, StringComparison.Ordinal);

        var errors = CatalogSchemas.Shared.Validate(CatalogSchemas.Catalog, YamlJsonReader.Read(yaml).Root);

        Assert.Equal([new SchemaError(string.Empty, "Das Pflichtfeld «taxpayer_kind» fehlt.")], errors);
    }

    [Fact]
    public void Valid_file_has_no_errors()
    {
        Assert.Empty(CatalogSchemas.Shared.Validate(CatalogSchemas.Catalog, YamlJsonReader.Read(ValidCatalog).Root));
    }

    /// <summary>
    /// Die Bibliothek listet bei einer ungültigen Datei auch die nicht erfüllte Bedingung eines <c>if</c>. Solche Einträge
    /// fallen weg; übrig bleiben die echten Fehler.
    /// </summary>
    [Fact]
    public void Errors_from_if_conditions_are_left_out()
    {
        const string schema =
            """
            {
              "type": "object",
              "properties": {
                "a": { "type": "string" },
                "b": { "if": { "const": "x" }, "then": { "maxLength": 1 } }
              }
            }
            """;
        var validator = new JsonValidator(schema, new JsonValidatorOptions { DefaultDialect = DialectKind.Draft7 });

        var result = validator.Validate("""{ "a": 1, "b": "y" }""", new JsonSchemaOptions { OutputFormat = OutputFormat.List });
        string[] locations = [.. result.ValidationErrors.Select(error => error.RelativeKeywordLocation?.ToString() ?? string.Empty)];

        Assert.False(result.IsValid);
        Assert.Contains(locations, CatalogSchemas.IsUnderIf);
        Assert.Equal(["/properties/a/type"], locations.Where(location => !CatalogSchemas.IsUnderIf(location)));
    }

    private static void Walk(JsonNode? schema, string path, List<string> problems)
    {
        if (schema is not JsonObject map)
        {
            return;
        }

        foreach (var (keyword, value) in map)
        {
            var at = $"{path}/{keyword}";
            if (!AllowedKeywords.Contains(keyword))
            {
                problems.Add($"{at}: «{keyword}» ist nicht vorgesehen.");
                continue;
            }

            switch (keyword)
            {
                case "properties" or "patternProperties" or "definitions":
                    foreach (var (name, child) in value!.AsObject())
                    {
                        Walk(child, $"{at}/{name}", problems);
                    }

                    break;
                case "items" or "allOf" when value is JsonArray list:
                    for (var index = 0; index < list.Count; index++)
                    {
                        Walk(list[index], $"{at}/{index}", problems);
                    }

                    break;
                case "items" or "additionalProperties" or "if" or "then" or "else":
                    Walk(value, at, problems);
                    break;
            }
        }
    }

    private static void CollectSchemaFields(JsonNode? node, SortedSet<string> fields)
    {
        switch (node)
        {
            case JsonObject map:
                foreach (var (name, value) in map)
                {
                    if (name == "properties" && value is JsonObject properties)
                    {
                        foreach (var (field, _) in properties)
                        {
                            fields.Add(field);
                        }
                    }

                    CollectSchemaFields(value, fields);
                }

                break;
            case JsonArray list:
                foreach (var item in list)
                {
                    CollectSchemaFields(item, fields);
                }

                break;
        }
    }

    private static void CollectModelFields(JsonTypeInfo info, SortedSet<string> fields, HashSet<Type> seen)
    {
        if (!seen.Add(info.Type))
        {
            return;
        }

        switch (info.Kind)
        {
            case JsonTypeInfoKind.Object:
                foreach (var property in info.Properties)
                {
                    fields.Add(property.Name);
                    if (Resolve(property.PropertyType) is { } child)
                    {
                        CollectModelFields(child, fields, seen);
                    }
                }

                break;
            case JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary:
                if (info.ElementType is { } element && Resolve(element) is { } item)
                {
                    CollectModelFields(item, fields, seen);
                }

                break;
        }

        static JsonTypeInfo? Resolve(Type type) =>
            CatalogJsonContext.Default.GetTypeInfo(Nullable.GetUnderlyingType(type) ?? type);
    }
}
