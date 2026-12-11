using System.Text.Json;

using TaxBear.Catalog.Model;
using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Vermerk «Kanton und Bund unterschiedlich» (AK-3.3), berechnet aus Steuerhoheiten, Steuerarten, Werten und den als
/// Unterschied gekennzeichneten Angaben (Entscheidungsprotokoll vom 2026-12-11, Task 1.8c). Im Testkatalog gilt der
/// Testabzug für Kanton und Bund mit verschiedenen Steuerarten und Werten, die Testcheckliste nur für den Kanton.
/// </summary>
public sealed class DifferenceNoteTests : IDisposable
{
    private const string Deductions = "deductions.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    /// <summary>Kanton Einkommen und Vermögen, Bund nur Einkommen; Höchstbetrag beim Kanton 1000, beim Bund 0.7.</summary>
    [Fact]
    public void Different_tax_kinds_and_values_show_the_note()
    {
        Assert.Equal(DifferenceReasons.TaxKinds | DifferenceReasons.ParameterValues, ReasonsOf("testabzug"));
    }

    [Fact]
    public void Entry_for_only_one_jurisdiction_shows_the_note()
    {
        Assert.Equal(DifferenceReasons.Jurisdictions, ReasonsOf("test-checkliste"));
    }

    /// <summary>Gleiche Steuerarten und gleiche Werte, die einseitige Bedingung allein: kein Vermerk.</summary>
    [Fact]
    public void Entry_without_differences_has_no_note()
    {
        WithoutTaxKindAndValueDifferences();

        Valid(fixture);
        Assert.Equal(DifferenceReasons.None, ReasonsOf("testabzug"));
        Assert.False(DifferenceNote.Applies(YearOfFixture(), EntryOf("testabzug")));
    }

    /// <summary>Nur eine als Unterschied gekennzeichnete Angabe löst den Vermerk aus, eine einseitige oder gleichwertige nicht.</summary>
    [Theory]
    [InlineData("one_sided", DifferenceReasons.None)]
    [InlineData("equivalent", DifferenceReasons.None)]
    [InlineData("difference", DifferenceReasons.Statements)]
    public void Only_a_difference_in_a_statement_shows_the_note(string comparison, DifferenceReasons reasons)
    {
        WithoutTaxKindAndValueDifferences();
        fixture.SetCantonCondition("Erfundene Bedingung nur Kanton.", comparison);
        fixture.AddFederalCondition("Erfundene Bedingung nur Bund.", comparison);

        Valid(fixture);
        Assert.Equal(reasons, ReasonsOf("testabzug"));
    }

    /// <summary>Auch ein Posten einer Checkliste kann den Unterschied tragen; die Checkliste gilt dafür für Kanton und Bund.</summary>
    [Fact]
    public void Difference_in_a_checklist_item_shows_the_note()
    {
        fixture.AddConfederationToChecklist();
        fixture.Replace(Deductions, "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]", "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]\n        comparison: difference");

        Valid(fixture);
        Assert.Equal(DifferenceReasons.Statements, ReasonsOf("test-checkliste"));
    }

    /// <summary>Ebenso eine Einzelangabe oder ein Beleg eines Postens, der für Kanton und Bund gilt.</summary>
    [Theory]
    [InlineData("{ de: \"Erfundene Einzelangabe zum Posten.\" }")]
    [InlineData("{ de: \"Erfundener Beleg zum Posten.\" }")]
    public void Difference_in_a_statement_of_a_checklist_item_shows_the_note(string text)
    {
        fixture.ChecklistForCantonAndConfederation();
        fixture.Replace(Deductions, text, $"{text}\n            jurisdictions: [be]\n            comparison: difference");

        Valid(fixture);
        Assert.Equal(DifferenceReasons.Statements, ReasonsOf("test-checkliste"));
    }

    /// <summary>Zahlen gelten unabhängig von der Schreibweise als gleich; ein leerer Wert ist weder gleich noch verschieden.</summary>
    [Theory]
    [InlineData("0.7", "0.70", true)]
    [InlineData("1000", "1000.0", true)]
    [InlineData("1000", "0.7", false)]
    [InlineData("\"--03-31\"", "\"--03-31\"", true)]
    [InlineData("\"--03-31\"", "\"--04-30\"", false)]
    [InlineData("\"1000\"", "1000", false)]
    [InlineData("null", "0.7", null)]
    [InlineData("0.7", "null", null)]
    public void Values_are_compared_by_value(string left, string right, bool? same)
    {
        Assert.Equal(same, DifferenceNote.SameValue(Parse(left), Parse(right)));
    }

    [Fact]
    public void Missing_value_is_neither_same_nor_different()
    {
        Assert.Null(DifferenceNote.SameValue(null, Parse("0.7")));
    }

    /// <summary>Kanton nur Einkommen wie der Bund, Höchstbetrag beim Bund gleich wie beim Kanton, in anderer Schreibweise.</summary>
    private void WithoutTaxKindAndValueDifferences()
    {
        fixture.Replace(Deductions, "tax_kinds: [income, wealth]\n        automatic: false", "tax_kinds: [income]\n        automatic: false");
        fixture.Replace("parameters.ch.yaml", "value: 0.7", "value: 1000.00");
    }

    private DifferenceReasons ReasonsOf(string id) => DifferenceNote.Reasons(YearOfFixture(), EntryOf(id));

    private CatalogYearResult YearOfFixture() => Assert.Single(Validate(fixture).Years);

    private DeductionEntry EntryOf(string id)
    {
        var deductions = YearOfFixture().Deductions;
        Assert.NotNull(deductions);
        return Assert.Single(deductions.Deductions, candidate => candidate.Id == id);
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
