using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

using TaxBear.Catalog.Yaml;

namespace TaxBear.Catalog.Tests;

/// <summary>YAML nach dem Core Schema von YAML 1.2, ohne Überraschungen (plan.md, Entscheidungsprotokoll vom 2026-12-11).</summary>
public sealed class YamlJsonReaderTests
{
    [Theory]
    [InlineData("1500")]
    [InlineData("0.7")]
    [InlineData("-3")]
    [InlineData("0")]
    [InlineData("1234.50")]
    public void Plain_decimal_numbers_become_numbers(string text)
    {
        var value = Value($"a: {text}");

        Assert.Equal(JsonValueKind.Number, value!.GetValueKind());
        Assert.Equal(decimal.Parse(text, CultureInfo.InvariantCulture), value.GetValue<decimal>());
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("FALSE", false)]
    public void Booleans_follow_yaml_1_2(string text, bool expected)
    {
        Assert.Equal(expected, Value($"a: {text}")!.GetValue<bool>());
    }

    [Theory]
    [InlineData("a:")]
    [InlineData("a: ~")]
    [InlineData("a: null")]
    [InlineData("a: Null")]
    [InlineData("a: NULL")]
    public void Empty_values_become_null(string yaml)
    {
        var root = Read(yaml);

        Assert.True(root.ContainsKey("a"));
        Assert.Null(root["a"]);
    }

    /// <summary>YAML 1.1 hätte yes, no und on als Ja/Nein und Datumsangaben als Zeitpunkte gelesen.</summary>
    [Theory]
    [InlineData("yes")]
    [InlineData("no")]
    [InlineData("on")]
    [InlineData("2099-01-15")]
    [InlineData("--03-31")]
    [InlineData("6.1.2")]
    [InlineData("be:testabzug.alter")]
    [InlineData("\"1500\"")]
    [InlineData("'true'")]
    [InlineData("\"\"")]
    public void Everything_else_stays_text(string text)
    {
        Assert.Equal(JsonValueKind.String, Value($"a: {text}")!.GetValueKind());
    }

    [Theory]
    [InlineData("+1")]
    [InlineData("05")]
    [InlineData("1e3")]
    [InlineData("1.")]
    [InlineData(".5")]
    [InlineData("0x1F")]
    [InlineData("0o17")]
    [InlineData(".inf")]
    [InlineData("-.inf")]
    [InlineData(".nan")]
    public void Other_number_forms_are_errors(string text)
    {
        var exception = Assert.Throws<YamlFormatException>(() => YamlJsonReader.Read($"a: {text}"));

        Assert.Equal(new YamlPosition(1, 4), exception.Position);
        Assert.Contains($"Die Zahl {text} ist in dieser Schreibweise nicht erlaubt.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Too_large_number_is_an_error()
    {
        var exception = Assert.Throws<YamlFormatException>(() => YamlJsonReader.Read("a: 99999999999999999999999999999999"));

        Assert.Equal("Die Zahl 99999999999999999999999999999999 ist zu gross.", exception.Message);
    }

    [Theory]
    [InlineData("a: &wert 1\nb: 2", 1, "Anker (&wert) sind im Katalog nicht erlaubt.")]
    [InlineData("a: 1\nb: *wert", 2, "Aliase (*wert) sind im Katalog nicht erlaubt.")]
    [InlineData("a: !!str 1", 1, "Tags (")]
    [InlineData("a: !eigen x", 1, "Tags (")]
    [InlineData("a: 1\na: 2", 2, "Der Schlüssel «a» kommt doppelt vor.")]
    [InlineData("? [a]\n: 1", 1, "Schlüssel müssen einfache Texte sein.")]
    [InlineData("a: 1\n---\nb: 2", 2, "Die Datei enthält mehr als ein YAML-Dokument.")]
    [InlineData("", 1, "Die Datei ist leer.")]
    [InlineData("# nur ein Kommentar\n", 1, "Die Datei ist leer.")]
    public void Unsupported_yaml_is_an_error(string yaml, int line, string message)
    {
        var exception = Assert.Throws<YamlFormatException>(() => YamlJsonReader.Read(yaml));

        Assert.Equal(line, exception.Position.Line);
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a: [1, 2\nb: 3")]
    [InlineData("a: [1, 2")]
    [InlineData("a:\n\t- 1")]
    [InlineData("a: \"offen")]
    public void Syntax_errors_have_a_position(string yaml)
    {
        var exception = Assert.Throws<YamlFormatException>(() => YamlJsonReader.Read(yaml));

        Assert.StartsWith("YAML-Syntaxfehler", exception.Message, StringComparison.Ordinal);
        Assert.True(exception.Position.Line >= 1);
    }

    [Fact]
    public void Directive_is_allowed()
    {
        Assert.Equal(1m, Value("%YAML 1.2\n---\na: 1")!.GetValue<decimal>());
    }

    [Fact]
    public void Positions_point_to_keys_and_items()
    {
        var document = YamlJsonReader.Read("a:\n  - x\n  - { b: 1 }\n");

        Assert.Equal(new YamlPosition(1, 1), document.PositionOf(string.Empty));
        Assert.Equal(new YamlPosition(1, 1), document.PositionOf("/a"));
        Assert.Equal(new YamlPosition(2, 5), document.PositionOf("/a/0"));
        Assert.Equal(new YamlPosition(3, 5), document.PositionOf("/a/1"));
        Assert.Equal(new YamlPosition(3, 7), document.PositionOf("/a/1/b"));
        Assert.Equal(new YamlPosition(3, 5), document.PositionOf("/a/1/c"));
    }

    [Fact]
    public void Keys_with_slash_or_tilde_are_escaped_in_pointers()
    {
        var document = YamlJsonReader.Read("a: 1\nb/c~d: 2");

        Assert.Equal("b~1c~0d", YamlJsonReader.EscapePointerSegment("b/c~d"));
        Assert.Equal(new YamlPosition(2, 1), document.PositionOf("/b~1c~0d"));
        Assert.Equal(2m, document.Root!["b/c~d"]!.GetValue<decimal>());
    }

    private static JsonObject Read(string yaml) => Assert.IsType<JsonObject>(YamlJsonReader.Read(yaml).Root);

    private static JsonNode? Value(string yaml) => Read(yaml)["a"];
}
