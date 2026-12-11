using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Fingerprints;

/// <summary>Fingerprint eines Eintrags und die feste JSON-Form, aus der er berechnet ist.</summary>
public sealed record Fingerprint(string Value, string Canonical);

/// <summary>
/// Fingerprint für den Verifizierungsvermerk (plan.md, Entscheidungsprotokoll vom 2026-12-11): SHA-256 über eine feste
/// JSON-Form aus Art des Eintrags, Steuerjahr, Steuerhoheit (bei Parametern), dem ganzen Eintrag ohne <c>verified</c> und
/// ID, URL und SHA-256 jeder verwendeten Quelle aus dem Register. Ändert sich davon etwas, verfällt die Verifizierung (AK-6.4).
/// </summary>
public static class EntryFingerprint
{
    /// <summary>Version der festen Form; steigt, falls sich die Form je ändern muss.</summary>
    public const int FormatVersion = 1;

    public const string ParameterType = "parameter";
    public const string DeductionType = "deduction";

    private const string VerifiedField = "verified";
    private const string SourceField = "source";

    /// <summary>IDs aller Quellen im Eintrag, d. h. aller Werte von Feldern namens <c>source</c>, sortiert und ohne Doppel.</summary>
    public static IReadOnlyList<string> SourceIds(JsonObject entry)
    {
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        Collect(entry, ids);
        return [.. ids];

        static void Collect(JsonNode? node, SortedSet<string> ids)
        {
            switch (node)
            {
                case JsonObject map:
                    foreach (var (name, value) in map)
                    {
                        if (name == SourceField && value is JsonValue id && id.GetValueKind() == JsonValueKind.String)
                        {
                            ids.Add(id.GetValue<string>());
                        }
                        else
                        {
                            Collect(value, ids);
                        }
                    }

                    break;
                case JsonArray list:
                    foreach (var item in list)
                    {
                        Collect(item, ids);
                    }

                    break;
            }
        }
    }

    /// <param name="type"><see cref="ParameterType"/> oder <see cref="DeductionType"/>.</param>
    /// <param name="jurisdiction">Steuerhoheit eines Parameters; bei Abzügen <c>null</c>.</param>
    /// <param name="entry">Der Eintrag, wie er in der Datei steht.</param>
    /// <param name="sources">Die Quellen aus <see cref="SourceIds"/>, aufgelöst im Register des Steuerjahrs.</param>
    public static Fingerprint Compute(string type, int taxYear, string? jurisdiction, JsonObject entry, IEnumerable<SourceEntry> sources)
    {
        var content = (JsonObject)entry.DeepClone();
        content.Remove(VerifiedField);

        var root = new JsonObject
        {
            ["fingerprint_version"] = FormatVersion,
            ["type"] = type,
            ["tax_year"] = taxYear,
            ["jurisdiction"] = jurisdiction,
            ["entry"] = content,
            ["sources"] = new JsonArray(
            [
                .. sources
                    .DistinctBy(source => source.Id, StringComparer.Ordinal)
                    .OrderBy(source => source.Id, StringComparer.Ordinal)
                    .Select(source => new JsonObject { ["id"] = source.Id, ["url"] = source.Url, ["sha256"] = source.Sha256 }),
            ]),
        };

        var canonical = CanonicalJson.Write(root);
        return new Fingerprint(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))), canonical);
    }
}

/// <summary>
/// Feste JSON-Form, angelehnt an RFC 8785: Schlüssel nach Ordinalwert sortiert, keine Leerzeichen, Texte nur mit den
/// nötigen Escapes. Felder ohne Wert (null, leere Liste, leeres Objekt) fallen weg; Zahlen stehen als Dezimalzahl ohne
/// Exponent und ohne überflüssige Nullen (1500, 0.7).
/// </summary>
internal static class CanonicalJson
{
    public static string Write(JsonNode? node)
    {
        var builder = new StringBuilder();
        WriteNode(Clean(node), builder);
        return builder.ToString();
    }

    /// <summary>Entfernt Felder ohne Wert, rekursiv. Ein Objekt oder eine Liste ohne Inhalt wird selbst zu null.</summary>
    private static JsonNode? Clean(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject map:
                var cleanMap = new JsonObject();
                foreach (var (name, value) in map)
                {
                    if (Clean(value) is { } cleaned)
                    {
                        cleanMap[name] = cleaned;
                    }
                }

                return cleanMap.Count > 0 ? cleanMap : null;
            case JsonArray list:
                return list.Count > 0 ? new JsonArray([.. list.Select(Clean)]) : null;
            case JsonValue value when value.GetValueKind() == JsonValueKind.Null:
                return null;
            default:
                return node?.DeepClone();
        }
    }

    private static void WriteNode(JsonNode? node, StringBuilder builder)
    {
        switch (node)
        {
            case null:
                builder.Append("null");
                break;
            case JsonObject map:
                builder.Append('{');
                var first = true;
                foreach (var (name, value) in map.OrderBy(property => property.Key, StringComparer.Ordinal))
                {
                    if (!first)
                    {
                        builder.Append(',');
                    }

                    first = false;
                    WriteString(name, builder);
                    builder.Append(':');
                    WriteNode(value, builder);
                }

                builder.Append('}');
                break;
            case JsonArray list:
                builder.Append('[');
                for (var index = 0; index < list.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }

                    WriteNode(list[index], builder);
                }

                builder.Append(']');
                break;
            case JsonValue value:
                switch (value.GetValueKind())
                {
                    case JsonValueKind.String:
                        WriteString(value.GetValue<string>(), builder);
                        break;
                    case JsonValueKind.Number:
                        builder.Append(Number(value));
                        break;
                    case JsonValueKind.True:
                        builder.Append("true");
                        break;
                    case JsonValueKind.False:
                        builder.Append("false");
                        break;
                    default:
                        builder.Append("null");
                        break;
                }

                break;
        }
    }

    /// <summary>Dezimalzahl ohne Exponent und ohne Nullen am Ende; 0 ohne Vorzeichen.</summary>
    internal static string Number(JsonValue value)
    {
        var number = decimal.Parse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);
        return number == 0m ? "0" : number.ToString("0.############################", CultureInfo.InvariantCulture);
    }

    /// <summary>Text in Anführungszeichen; escaped werden nur «"», «\» und Steuerzeichen (RFC 8785, Abschnitt 3.2.2.2).</summary>
    internal static void WriteString(string text, StringBuilder builder)
    {
        builder.Append('"');
        foreach (var character in text)
        {
            switch (character)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                case < ' ':
                    builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        builder.Append('"');
    }
}
