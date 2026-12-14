using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// JSON-Schema der Fallbeispiele für Editoren (<c>tests/cases/case.schema.json</c>), erzeugt aus dem Antwortmodell und den
/// Namen der Domain. Massgeblich bleibt <see cref="CaseLoader"/>; ein Test hält die Datei mit dem Register gleich.
/// </summary>
internal static class CaseSchema
{
    public const string RelativePath = "tests/cases/case.schema.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Text() => Generate().ToJsonString(Options) + "\n";

    public static JsonObject Generate()
    {
        var definitions = new JsonObject();
        foreach (var kind in ScopeKinds.Names.Values)
        {
            definitions[ScopeKinds.Names.NameOf(kind)] = Entity(kind);
        }

        definitions["expected_rule"] = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Array("reason", "sources", "lines"),
            ["properties"] = new JsonObject
            {
                ["reason"] = Text("Begründung mit den Bedingungen, die erfüllt oder nicht erfüllt sind"),
                ["sources"] = new JsonObject
                {
                    ["type"] = "array",
                    ["minItems"] = 1,
                    ["items"] = new JsonObject { ["$ref"] = "#/definitions/source" },
                },
                ["lines"] = new JsonObject
                {
                    ["type"] = "array",
                    ["description"] = "Erwartete Zeilen; fehlende Zeilen ergeben not_applicable oder not_offered",
                    ["items"] = new JsonObject { ["$ref"] = "#/definitions/line" },
                },
                ["tips"] = new JsonObject
                {
                    ["type"] = "array",
                    ["description"] = "Erwartete Tipps fürs nächste Jahr; ohne die Liste liefert die Regel keine",
                    ["items"] = new JsonObject { ["$ref"] = "#/definitions/tip" },
                },
            },
        };
        definitions["tip"] = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Array("scope", "tip"),
            ["properties"] = new JsonObject
            {
                ["scope"] = ScopeText(),
                ["tip"] = new JsonObject
                {
                    ["type"] = "string",
                    ["pattern"] = "^[a-z0-9]+(_[a-z0-9]+)*$",
                    ["description"] = "Schlüssel des Tipps beim Abzug unter tips in deductions.yaml",
                },
            },
        };
        definitions["source"] = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Array("source", "locator"),
            ["properties"] = new JsonObject
            {
                ["source"] = new JsonObject
                {
                    ["type"] = "string",
                    ["pattern"] = "^[a-z0-9]+(-[a-z0-9]+)*$",
                    ["description"] = "ID der Quelle im Register des Steuerjahrs (catalog/<jahr>/sources.yaml)",
                },
                ["locator"] = Text("Fundstelle, z. B. Seite, Artikel oder Ziffer"),
            },
        };
        definitions["line"] = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Array("jurisdiction", "tax_kind", "scope", "status"),
            ["properties"] = new JsonObject
            {
                ["jurisdiction"] = new JsonObject
                {
                    ["type"] = "string",
                    ["pattern"] = "^[a-z]{2}$",
                    ["description"] = "Steuerhoheit aus catalog.yaml, z. B. be oder ch",
                },
                ["tax_kind"] = new JsonObject { ["enum"] = Array([.. TaxKinds.Names.Names]) },
                ["scope"] = ScopeText(),
                ["status"] = new JsonObject { ["enum"] = Array([.. Applicabilities.Names.Names]) },
                ["limit"] = Amount("Höchstbetrag oder Pauschale in CHF; fehlt er, liefert die Regel keinen"),
                ["deductible"] = Amount("Abziehbarer Betrag in CHF; fehlt er, liefert die Regel keinen"),
            },
        };

        return new JsonObject
        {
            ["$schema"] = "http://json-schema.org/draft-07/schema#",
            ["title"] = "TaxBear: Fallbeispiel",
            ["description"] = "Ein Fallbeispiel in tests/cases/<jahr> (plan.md, Abschnitt 4, «Fallbeispiele»). Erzeugt aus dem Antwortmodell; nicht von Hand ändern.",
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Array("title", "profile", "expected"),
            ["properties"] = new JsonObject
            {
                ["title"] = Text("Kurzer Titel des Falls"),
                ["description"] = Text("Beschreibung des Falls"),
                ["profile"] = new JsonObject
                {
                    ["$ref"] = "#/definitions/household",
                    ["description"] = "Antworten: Felder des Haushalts ohne «household.»; unknown heisst «weiss nicht», ein fehlendes Feld «nicht gefragt»",
                },
                ["expected"] = new JsonObject
                {
                    ["type"] = "object",
                    ["description"] = "Erwartete Zeilen je Regel, nach der ID des Abzugs in deductions.yaml",
                    ["additionalProperties"] = false,
                    ["patternProperties"] = new JsonObject
                    {
                        ["^[a-z0-9]+(-[a-z0-9]+)*$"] = new JsonObject { ["$ref"] = "#/definitions/expected_rule" },
                    },
                },
            },
            ["definitions"] = definitions,
        };
    }

    private static JsonObject Entity(ScopeKind kind)
    {
        var properties = new JsonObject();
        var required = new JsonArray();
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived))
        {
            properties[field.Name] = Field(field);
            if (field.MinItems > 0)
            {
                required.Add(field.Name);
            }
        }

        var entity = new JsonObject
        {
            ["type"] = "object",
            ["description"] = $"Felder von {ScopeKinds.Names.NameOf(kind)}",
            ["additionalProperties"] = false,
        };
        if (required.Count > 0)
        {
            entity["required"] = required;
        }

        entity["properties"] = properties;
        return entity;
    }

    private static JsonObject Field(FieldDefinition field)
    {
        var description = field.Unit is { } unit ? $"{field.Description} ({Units.Names.NameOf(unit)})" : field.Description;
        var unknown = $"^{ProfileJson.UnknownValue}$";
        var schema = field.Kind switch
        {
            FieldKind.YesNo => new JsonObject { ["enum"] = new JsonArray(true, false, ProfileJson.UnknownValue) },
            FieldKind.Choice => new JsonObject { ["enum"] = Array([.. field.Values, ProfileJson.UnknownValue]) },
            FieldKind.MultiChoice => MultiChoice(field, unknown),
            FieldKind.List => List(field),
            _ => Number(field.Limits, unknown),
        };
        schema["description"] = description;
        return schema;
    }

    /// <summary>Mehrfachauswahl ohne Wiederholungen, mit der Mindestzahl Werte des Feldes; minItems gilt nur für Listen, nicht für unknown.</summary>
    private static JsonObject MultiChoice(FieldDefinition field, string unknown)
    {
        var schema = new JsonObject
        {
            ["type"] = Array("array", "string"),
            ["items"] = new JsonObject { ["enum"] = Array([.. field.Values]) },
            ["uniqueItems"] = true,
            ["pattern"] = unknown,
        };
        if (field.MinValues > 0)
        {
            schema["minItems"] = field.MinValues;
        }

        return schema;
    }

    /// <summary>Zahl, Betrag oder Jahr mit den Grenzen des Feldes; minimum und maximum gelten nur für Zahlen, nicht für unknown.</summary>
    private static JsonObject Number(NumberLimits limits, string unknown)
    {
        var schema = new JsonObject
        {
            ["type"] = Array(limits.Integer ? "integer" : "number", "string"),
            ["pattern"] = unknown,
        };
        if (limits.Minimum is { } minimum)
        {
            schema["minimum"] = minimum;
        }

        if (limits.Maximum is { } maximum)
        {
            schema["maximum"] = maximum;
        }

        return schema;
    }

    private static JsonObject List(FieldDefinition field)
    {
        var list = new JsonObject
        {
            ["type"] = "array",
            ["items"] = new JsonObject { ["$ref"] = $"#/definitions/{ScopeKinds.Names.NameOf(field.ItemKind!.Value)}" },
        };
        if (field.MinItems > 0)
        {
            list["minItems"] = field.MinItems;
        }

        if (field.MaxItems is { } max)
        {
            list["maxItems"] = max;
        }

        return list;
    }

    private static JsonObject Text(string description) => new()
    {
        ["type"] = "string",
        ["pattern"] = "\\S",
        ["description"] = description,
    };

    private static JsonObject Amount(string description) => new()
    {
        ["type"] = "number",
        ["minimum"] = 0,
        ["description"] = description,
    };

    private static JsonArray Array(params string[] values) => [.. values.Select(value => (JsonNode)value)];

    private static JsonObject ScopeText() => new()
    {
        ["type"] = "string",
        ["pattern"] = $"^(household|({string.Join("|", ScopeKinds.Names.Names.Skip(1))}):[1-9][0-9]*)$",
        ["description"] = "household oder Art und Nummer ab 1, z. B. person:1 oder child:2",
    };
}
