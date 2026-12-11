using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace TaxBear.Catalog.Yaml;

/// <summary>Position in einer YAML-Datei, Zeile und Spalte ab 1.</summary>
internal readonly record struct YamlPosition(int Line, int Column);

/// <summary>Eine YAML-Datei als JSON, mit der Position jedes Knotens (JSON-Pointer, bei Feldern die Position des Schlüssels).</summary>
internal sealed class YamlJsonDocument(JsonNode? root, IReadOnlyDictionary<string, YamlPosition> positions)
{
    public JsonNode? Root { get; } = root;

    /// <summary>Position des Knotens oder, wenn es ihn nicht gibt, des nächsten Elternknotens.</summary>
    public YamlPosition PositionOf(string pointer)
    {
        var current = pointer;
        while (true)
        {
            if (positions.TryGetValue(current, out var position))
            {
                return position;
            }

            if (current.Length == 0)
            {
                return new YamlPosition(1, 1);
            }

            current = current[..current.LastIndexOf('/')];
        }
    }
}

/// <summary>Die Datei ist kein gültiges YAML im Katalogformat.</summary>
internal sealed class YamlFormatException(string message, YamlPosition position) : Exception(message)
{
    public YamlPosition Position { get; } = position;
}

/// <summary>
/// Liest YAML nach dem Core Schema von YAML 1.2 in JSON (plan.md, Entscheidungsprotokoll vom 2026-12-11): ein Dokument je
/// Datei, keine Anker, Aliase und Tags, keine doppelten Schlüssel. Nur ungequotete Werte werden aufgelöst:
/// <c>null</c>, <c>~</c> und leer zu null, <c>true</c> und <c>false</c> zu Ja/Nein, Dezimalzahlen wie <c>1500</c> oder
/// <c>0.7</c> zu Zahlen. Andere Zahlschreibweisen (<c>+1</c>, <c>05</c>, <c>1e3</c>, <c>0x1F</c>, <c>.inf</c>) sind Fehler,
/// damit kein Wert unbemerkt anders gelesen wird. Alles andere bleibt Text, auch Datumsangaben und <c>yes</c>/<c>no</c>.
/// </summary>
internal static partial class YamlJsonReader
{
    public static YamlJsonDocument Read(string yaml)
    {
        var positions = new Dictionary<string, YamlPosition>(StringComparer.Ordinal);
        var parser = new Parser(new StringReader(yaml));
        var last = new YamlPosition(1, 1);

        try
        {
            parser.Consume<StreamStart>();
            if (parser.TryConsume<StreamEnd>(out _))
            {
                throw new YamlFormatException("Die Datei ist leer.", last);
            }

            // Eine Direktive wie %TAG ist harmlos, weil Tags ohnehin abgelehnt werden; die Auflösung folgt immer YAML 1.2.
            parser.Consume<DocumentStart>();
            positions[string.Empty] = ToPosition(parser.Current!.Start);
            var root = ReadNode(parser, string.Empty, positions, ref last);
            parser.Consume<DocumentEnd>();
            if (!parser.TryConsume<StreamEnd>(out _))
            {
                throw new YamlFormatException("Die Datei enthält mehr als ein YAML-Dokument.", ToPosition(parser.Current!.Start));
            }

            return new YamlJsonDocument(root, positions);
        }
        catch (YamlException exception)
        {
            throw new YamlFormatException($"YAML-Syntaxfehler: {exception.Message}", ToPosition(exception.Start));
        }
        catch (InvalidOperationException exception)
        {
            // YamlDotNet meldet manche Syntaxfehler, z. B. eine nicht geschlossene Liste am Dateiende, ohne Position.
            throw new YamlFormatException($"YAML-Syntaxfehler nach Zeile {last.Line}: {exception.Message}", last);
        }
    }

    private static JsonNode? ReadNode(IParser parser, string pointer, Dictionary<string, YamlPosition> positions, ref YamlPosition last)
    {
        var current = parser.Current ?? throw new YamlFormatException("Unerwartetes Dateiende.", last);
        last = ToPosition(current.Start);

        switch (current)
        {
            case AnchorAlias alias:
                throw new YamlFormatException($"Aliase (*{alias.Value}) sind im Katalog nicht erlaubt.", last);
            case NodeEvent node when !node.Anchor.IsEmpty:
                throw new YamlFormatException($"Anker (&{node.Anchor}) sind im Katalog nicht erlaubt.", last);
            case NodeEvent node when !node.Tag.IsEmpty:
                throw new YamlFormatException($"Tags ({node.Tag}) sind im Katalog nicht erlaubt.", last);
            case Scalar scalar:
                parser.MoveNext();
                return ResolveScalar(scalar);
            case SequenceStart:
                parser.MoveNext();
                var array = new JsonArray();
                while (!parser.TryConsume<SequenceEnd>(out _))
                {
                    var itemPointer = $"{pointer}/{array.Count.ToString(CultureInfo.InvariantCulture)}";
                    positions[itemPointer] = ToPosition(parser.Current!.Start);
                    array.Add(ReadNode(parser, itemPointer, positions, ref last));
                }

                return array;
            case MappingStart:
                parser.MoveNext();
                var map = new JsonObject();
                while (!parser.TryConsume<MappingEnd>(out _))
                {
                    if (parser.Current is not Scalar key || !key.Anchor.IsEmpty || !key.Tag.IsEmpty)
                    {
                        throw new YamlFormatException("Schlüssel müssen einfache Texte sein.", ToPosition(parser.Current!.Start));
                    }

                    last = ToPosition(key.Start);
                    if (map.ContainsKey(key.Value))
                    {
                        throw new YamlFormatException($"Der Schlüssel «{key.Value}» kommt doppelt vor.", last);
                    }

                    parser.MoveNext();
                    var propertyPointer = $"{pointer}/{EscapePointerSegment(key.Value)}";
                    positions[propertyPointer] = ToPosition(key.Start);
                    map[key.Value] = ReadNode(parser, propertyPointer, positions, ref last);
                }

                return map;
            default:
                throw new YamlFormatException($"Unerwartetes YAML-Element {current.GetType().Name}.", last);
        }
    }

    private static JsonNode? ResolveScalar(Scalar scalar)
    {
        if (scalar.Style != ScalarStyle.Plain)
        {
            return JsonValue.Create(scalar.Value);
        }

        var text = scalar.Value;
        switch (text)
        {
            case "" or "~" or "null" or "Null" or "NULL":
                return null;
            case "true" or "True" or "TRUE":
                return JsonValue.Create(true);
            case "false" or "False" or "FALSE":
                return JsonValue.Create(false);
        }

        if (DecimalNumber().IsMatch(text))
        {
            if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            {
                throw new YamlFormatException($"Die Zahl {text} ist zu gross.", ToPosition(scalar.Start));
            }

            return JsonValue.Create(number);
        }

        if (OtherNumber().IsMatch(text))
        {
            throw new YamlFormatException(
                $"Die Zahl {text} ist in dieser Schreibweise nicht erlaubt. Zahlen stehen als Dezimalzahl wie 1500 oder 0.7, "
                + "Texte, die wie Zahlen aussehen, in Anführungszeichen.",
                ToPosition(scalar.Start));
        }

        return JsonValue.Create(text);
    }

    /// <summary>JSON-Pointer nach RFC 6901: «~» wird zu «~0», «/» zu «~1».</summary>
    public static string EscapePointerSegment(string segment) =>
        segment.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static YamlPosition ToPosition(Mark mark) => new(checked((int)mark.Line), checked((int)mark.Column));

    [GeneratedRegex("^-?(0|[1-9][0-9]*)(\\.[0-9]+)?$")]
    private static partial Regex DecimalNumber();

    /// <summary>Ganze Zahlen und Gleitkommazahlen nach dem Core Schema von YAML 1.2, die nicht <see cref="DecimalNumber"/> sind.</summary>
    [GeneratedRegex("^([-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+|[-+]?(\\.[0-9]+|[0-9]+(\\.[0-9]*)?)([eE][-+]?[0-9]+)?|[-+]?\\.(inf|Inf|INF)|\\.(nan|NaN|NAN))$")]
    private static partial Regex OtherNumber();
}
