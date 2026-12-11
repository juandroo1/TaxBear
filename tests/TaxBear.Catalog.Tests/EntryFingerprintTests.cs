using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

using TaxBear.Catalog.Fingerprints;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;

namespace TaxBear.Catalog.Tests;

/// <summary>Fingerprint der Verifizierung (plan.md, Entscheidungsprotokoll vom 2026-12-11; AK-6.4).</summary>
public sealed class EntryFingerprintTests
{
    private const string Parameter =
        """
        key: test.max
        kind: cap
        unit: CHF
        scope: person
        value: 1500.50
        source: be-test
        locator: "Ziffer 1 «Test» \"zitiert\""
        verified: { by: sandro, at: 2099-01-02, fingerprint: "alt" }
        """;

    private static readonly SourceEntry Source = new(
        Id: "be-test",
        Title: "Testquelle",
        Publisher: "Testverwaltung",
        Jurisdictions: ["be"],
        Kind: "merkblatt",
        Version: "Fassung 2099",
        Url: "https://example.invalid/test.pdf",
        Retrieved: "2099-01-01",
        MediaType: "application/pdf",
        Size: 1,
        Sha256: new string('a', 64),
        ArchiveFile: "be-test.pdf",
        ArchiveUrl: null,
        ArchiveNote: "Erfunden.",
        Topics: ["test"],
        Note: null);

    [Fact]
    public void Canonical_form_is_fixed()
    {
        var fingerprint = Compute(Parameter);

        const string expected =
            "{\"entry\":{\"key\":\"test.max\",\"kind\":\"cap\",\"locator\":\"Ziffer 1 «Test» \\\"zitiert\\\"\",\"scope\":\"person\","
            + "\"source\":\"be-test\",\"unit\":\"CHF\",\"value\":1500.5},\"fingerprint_version\":1,\"jurisdiction\":\"be\","
            + "\"sources\":[{\"id\":\"be-test\",\"sha256\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\","
            + "\"url\":\"https://example.invalid/test.pdf\"}],\"tax_year\":2099,\"type\":\"parameter\"}";
        Assert.Equal(expected, fingerprint.Canonical);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(expected))), fingerprint.Value);
    }

    [Theory]
    [InlineData("verified: null")]
    [InlineData("note: null")]
    [InlineData("parameters: []")]
    [InlineData("messages: {}")]
    public void Verification_and_empty_fields_do_not_count(string extra)
    {
        var withoutVerification = Parameter.Replace("verified: { by: sandro, at: 2099-01-02, fingerprint: \"alt\" }", extra, StringComparison.Ordinal);

        Assert.Equal(Compute(Parameter).Value, Compute(withoutVerification).Value);
    }

    [Fact]
    public void Order_quotes_and_number_format_do_not_count()
    {
        const string other =
            """
            # gleicher Inhalt
            { locator: 'Ziffer 1 «Test» "zitiert"', value: 1500.5, source: "be-test", scope: person, unit: CHF, kind: "cap", key: test.max }
            """;

        Assert.Equal(Compute(Parameter).Value, Compute(other).Value);
    }

    [Theory]
    [InlineData("value: 1500.50", "value: 1500.60")]
    [InlineData("value: 1500.50", "value: null")]
    [InlineData("locator: \"Ziffer 1 «Test» \\\"zitiert\\\"\"", "locator: \"Ziffer 2\"")]
    [InlineData("unit: CHF", "unit: percent")]
    [InlineData("scope: person", "scope: household")]
    [InlineData("kind: cap", "kind: flat")]
    [InlineData("key: test.max", "key: test.min")]
    [InlineData("source: be-test", "source: be-test\nnote: \"Neu\"")]
    public void Every_change_of_the_entry_counts(string old, string replacement)
    {
        var changed = Parameter.Replace(old, replacement, StringComparison.Ordinal);

        Assert.NotEqual(Parameter, changed);
        Assert.NotEqual(Compute(Parameter).Value, Compute(changed).Value);
    }

    [Fact]
    public void Tax_year_jurisdiction_type_and_source_count()
    {
        var entry = Entry(Parameter);
        var original = EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", entry, [Source]).Value;

        string[] variants =
        [
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2098, "be", entry, [Source]).Value,
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "ch", entry, [Source]).Value,
            EntryFingerprint.Compute(EntryFingerprint.DeductionType, 2099, null, entry, [Source]).Value,
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", entry, [Source with { Sha256 = new string('b', 64) }]).Value,
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", entry, [Source with { Url = "https://example.invalid/neu.pdf" }]).Value,
        ];

        Assert.DoesNotContain(original, variants);
        Assert.Equal(variants.Length, variants.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Register_details_without_url_and_checksum_do_not_count()
    {
        var entry = Entry(Parameter);

        Assert.Equal(
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", entry, [Source]).Value,
            EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", entry, [Source with { Title = "Neuer Titel", Retrieved = "2099-02-01" }]).Value);
    }

    [Fact]
    public void Source_ids_come_from_all_levels()
    {
        var entry = Entry(
            """
            location: { source: be-c, locator: "S. 1" }
            jurisdictions:
              be: { sources: [ { source: be-a, locator: "1" }, { source: be-c, locator: "2" } ] }
            items:
              - documents: [ { text: x, sources: [ { source: ch-b, locator: "3" } ] } ]
            """);

        Assert.Equal(["be-a", "be-c", "ch-b"], EntryFingerprint.SourceIds(entry));
    }

    [Theory]
    [InlineData("1500.50", "1500.5")]
    [InlineData("0.0", "0")]
    [InlineData("-0", "0")]
    [InlineData("0.000001", "0.000001")]
    [InlineData("2000", "2000")]
    public void Numbers_have_no_trailing_zeros(string yaml, string expected)
    {
        var value = Assert.IsAssignableFrom<JsonValue>(Entry($"a: {yaml}")["a"]);

        Assert.Equal(expected, CanonicalJson.Number(value));
    }

    [Fact]
    public void Control_characters_are_escaped()
    {
        var builder = new StringBuilder();
        CanonicalJson.WriteString("a\u0001\"\\\n\tä", builder);

        Assert.Equal("\"a\\u0001\\\"\\\\\\n\\tä\"", builder.ToString());
    }

    private static JsonObject Entry(string yaml) => Assert.IsType<JsonObject>(YamlJsonReader.Read(yaml).Root);

    private static Fingerprint Compute(string yaml) =>
        EntryFingerprint.Compute(EntryFingerprint.ParameterType, 2099, "be", Entry(yaml), [Source]);
}
