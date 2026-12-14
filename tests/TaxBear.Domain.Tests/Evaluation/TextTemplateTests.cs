using System.Text.Json;

using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Evaluation;

/// <summary>Platzhalter in Texten des Katalogs und im Berechnungsweg (Entscheidungsprotokoll vom 2026-12-14, Task 4.1).</summary>
public sealed class TextTemplateTests
{
    private static readonly TaxYearParameters Parameters = TaxYearParameters.From(Catalog());

    [Fact]
    public void Parameters_are_listed_in_their_order_without_calculation_names()
    {
        var references = TextTemplate.Parameters("Von {ch:abzug.max} und {be:abzug.prozent}, {betrag} und {be:abzug.max}.").ToList();

        Assert.Equal([ParameterRef.Parse("ch:abzug.max"), ParameterRef.Parse("be:abzug.prozent"), ParameterRef.Parse("be:abzug.max")], references);
    }

    [Fact]
    public void Parameters_are_replaced_by_their_values_and_units()
    {
        var text = TextTemplate.Resolve("Höchstens {be:abzug.max}, also {be:abzug.prozent} bis {be:frist.stichtag}.", Parameters);

        Assert.Equal(
            [
                TextSegment.Literal("Höchstens "),
                TextSegment.Of(new DisplayValue(1000m, null, Unit.Chf)),
                TextSegment.Literal(", also "),
                TextSegment.Of(new DisplayValue(3m, null, Unit.Percent)),
                TextSegment.Literal(" bis "),
                TextSegment.Of(new DisplayValue(null, new MonthDay(6, 30), Unit.MonthDay)),
                TextSegment.Literal("."),
            ],
            text.Segments);
    }

    [Fact]
    public void Placeholders_without_value_stay_as_missing_values()
    {
        var text = TextTemplate.Resolve("{be:abzug.leer} und {be:gibt.es.nicht} und {betrag}", Parameters);

        Assert.Equal(
            [TextSegment.Missing, TextSegment.Literal(" und "), TextSegment.Missing, TextSegment.Literal(" und "), TextSegment.Missing],
            text.Segments);
    }

    [Fact]
    public void Calculation_values_replace_their_names()
    {
        var values = new List<CalculationValue> { new("betrag", 1234.5m, Unit.Chf), new("strecke", 12m, null) };

        var text = TextTemplate.Resolve("{strecke} km, {betrag}; {be:abzug.max}; {fehlt}", Parameters, values);

        Assert.Equal(
            [
                TextSegment.Of(new DisplayValue(12m, null, null)),
                TextSegment.Literal(" km, "),
                TextSegment.Of(new DisplayValue(1234.5m, null, Unit.Chf)),
                TextSegment.Literal("; "),
                TextSegment.Of(new DisplayValue(1000m, null, Unit.Chf)),
                TextSegment.Literal("; "),
                TextSegment.Missing,
            ],
            text.Segments);
    }

    [Fact]
    public void Text_without_placeholders_is_one_piece()
    {
        Assert.Equal([TextSegment.Literal("Ohne Wert.")], TextTemplate.Resolve("Ohne Wert.", Parameters).Segments);
        Assert.Empty(TextTemplate.Resolve(string.Empty, Parameters).Segments);
    }

    [Fact]
    public void Resolved_texts_are_equal_when_they_show_the_same()
    {
        var first = TextTemplate.Resolve("Bis {be:abzug.max}.", Parameters);
        var same = TextTemplate.Resolve("Bis {be:abzug.max}.", Parameters);
        var otherValue = TextTemplate.Resolve("Bis {ch:abzug.max}.", Parameters);
        var sameValue = TextTemplate.Resolve("Bis {ch:abzug.gleich}.", Parameters);

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, otherValue);
        Assert.Equal(first, sameValue);
    }

    private static TaxYearCatalog Catalog() =>
        new(
            2026,
            "draft",
            null,
            true,
            "natural_person",
            new Dictionary<string, CatalogJurisdiction> { ["be"] = new(["income"]), ["ch"] = new(["income"]) },
            new Dictionary<string, IReadOnlyList<CatalogParameter>>
            {
                ["be"] =
                [
                    Parameter("abzug.max", "CHF", "1000"),
                    Parameter("abzug.prozent", "percent", "3"),
                    Parameter("abzug.leer", "CHF", null),
                    Parameter("frist.stichtag", "month_day", "\"--06-30\""),
                ],
                ["ch"] = [Parameter("abzug.max", "CHF", "800"), Parameter("abzug.gleich", "CHF", "1000")],
            },
            [],
            [],
            [],
            [],
            []);

    private static CatalogParameter Parameter(string key, string unit, string? value) =>
        new(key, "cap", unit, "person", value is null ? null : JsonDocument.Parse(value).RootElement, "be-test", "Ziffer 1", false);
}
