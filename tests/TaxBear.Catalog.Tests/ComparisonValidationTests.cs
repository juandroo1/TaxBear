using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Kennzeichnung der Angaben, die nur für einen Teil der Steuerhoheiten ihres Abzugs bzw. Postens gelten (<c>comparison</c>;
/// Entscheidungsprotokoll vom 2026-12-11, Task 1.8c). Im Testkatalog gilt die Bedingung 1 des Testabzugs nur für den Kanton
/// und ist einseitig.
/// </summary>
public sealed class ComparisonValidationTests : IDisposable
{
    private const string Deductions = "deductions.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Narrower_statement_needs_a_comparison()
    {
        fixture.Replace(Deductions, "        comparison: one_sided\n", string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1", "Die Angabe gilt nur für «be»; comparison fehlt: difference, one_sided oder equivalent.");
    }

    /// <summary>Gilt eine Angabe für alle Steuerhoheiten ihres Abzugs bzw. Postens, ist sie mit nichts zu vergleichen.</summary>
    [Theory]
    [InlineData("{ de: \"Erfundener Beleg.\" }", "{ de: \"Erfundener Beleg.\" }\n        comparison: difference", "/deductions/0/documents/0/comparison")]
    [InlineData("text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]", "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]\n        comparison: one_sided", "/deductions/1/items/0/comparison")]
    [InlineData("{ de: \"Erfundene Einzelangabe zum Posten.\" }", "{ de: \"Erfundene Einzelangabe zum Posten.\" }\n            comparison: equivalent", "/deductions/1/items/0/details/0/comparison")]
    public void Comparison_only_where_a_statement_is_narrower(string find, string replace, string pointer)
    {
        fixture.Replace(Deductions, find, replace);

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, pointer, "comparison steht nur bei Angaben, die nicht für alle Steuerhoheiten ihres Abzugs bzw. Postens gelten.");
    }

    [Fact]
    public void Comparison_has_known_values()
    {
        fixture.Replace(Deductions, "comparison: one_sided", "comparison: einseitig");

        SingleIssue(fixture, CatalogIssueCode.Schema, Deductions, "/deductions/0/conditions/1/comparison", "Der Wert «einseitig» ist nicht erlaubt. Erlaubt: «difference», «one_sided», «equivalent».");
    }

    /// <summary>
    /// Die Seite einer Quelle ergibt sich aus dem Präfix ihrer ID, nicht aus den Steuerhoheiten im Register: Die
    /// Testwegleitung führt das Register für Kanton und Bund, sie ist aber eine Quelle des Kantons. Nur eine einseitige Angabe
    /// muss sich auf Quellen ihrer Seite beschränken; ein Unterschied darf die andere Seite zitieren.
    /// </summary>
    [Theory]
    [InlineData("one_sided", true)]
    [InlineData("difference", false)]
    public void One_sided_statement_cites_only_sources_of_its_side(string comparison, bool reported)
    {
        fixture.Replace(
            Deductions,
            "jurisdictions: [be]\n        comparison: one_sided\n        sources:\n          - { source: be-test-merkblatt, locator: \"Ziffer 12\" }",
            $"jurisdictions: [ch]\n        comparison: {comparison}\n        sources:\n          - {{ source: ch-test-kreisschreiben, locator: \"Ziffer 12\" }}\n          - {{ source: be-test-wegleitung, locator: \"S. 25\" }}");

        if (reported)
        {
            SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/sources/1/source", "Eine einseitige Angabe (comparison: one_sided) nennt nur Quellen von «ch»; «be-test-wegleitung» ist laut Präfix eine Quelle von «be».");
        }
        else
        {
            Valid(fixture);
        }
    }

    [Fact]
    public void Equivalent_statement_needs_its_counterpart()
    {
        fixture.SetCantonCondition("Erfundene Bedingung nur Kanton.", "equivalent");

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/comparison", "Zur gleichwertigen Angabe (comparison: equivalent) fehlt direkt davor oder danach das Gegenstück für «ch».");
    }

    [Fact]
    public void Equivalent_statements_next_to_each_other_are_valid()
    {
        fixture.SetCantonCondition("Erfundene Bedingung nur Kanton.", "equivalent");
        fixture.AddFederalCondition("Erfundene Bedingung nur Bund.", "equivalent");

        Valid(fixture);
    }

    /// <summary>Die App zeigt gleichwertige Angaben nebeneinander; dazwischen steht keine andere Angabe.</summary>
    [Fact]
    public void Equivalent_counterpart_stands_next_to_the_statement()
    {
        fixture.SetCantonCondition("Erfundene Bedingung nur Kanton.", "equivalent");
        fixture.AddFederalCondition("Erfundene Bedingung nur Bund.", "equivalent");
        fixture.Replace(
            Deductions,
            "{ source: be-test-merkblatt, locator: \"Ziffer 12\" }\n",
            "{ source: be-test-merkblatt, locator: \"Ziffer 12\" }\n      - text: { de: \"Erfundene Bedingung dazwischen.\" }\n        sources:\n          - { source: be-test-wegleitung, locator: \"S. 26\" }\n");

        var issues = Validate(fixture).Issues;

        Assert.Equal(["/deductions/0/conditions/1/comparison", "/deductions/0/conditions/3/comparison"], issues.Select(issue => issue.Pointer));
        Assert.Contains("das Gegenstück für «ch»", issues[0].Message, StringComparison.Ordinal);
        Assert.Contains("das Gegenstück für «be»", issues[1].Message, StringComparison.Ordinal);
    }

    /// <summary>Gleich lautende Angaben mit verschiedenen Werten sind ein Unterschied (Testabzug: Kanton 1000, Bund 0.7).</summary>
    [Theory]
    [InlineData("equivalent", true)]
    [InlineData("difference", false)]
    public void Twin_statements_with_different_values_are_a_difference(string comparison, bool reported)
    {
        fixture.SetCantonCondition("Bis {be:testabzug.max}.", comparison);
        fixture.AddFederalCondition("Bis {ch:testabzug.max}.", comparison);

        if (reported)
        {
            HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/comparison", "Die Angabe lautet gleich wie /deductions/0/conditions/2 für «ch», der Wert von «testabzug.max» weicht aber ab; das ist ein Unterschied (comparison: difference).");
            HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/2/comparison", "Die Angabe lautet gleich wie /deductions/0/conditions/1 für «be», der Wert von «testabzug.max» weicht aber ab");
            Assert.Equal(2, Validate(fixture).Issues.Count);
        }
        else
        {
            Valid(fixture);
        }
    }

    /// <summary>Gleich lautende Angaben ohne abweichenden Wert sind gleichwertig, auch ohne Platzhalter.</summary>
    [Theory]
    [InlineData("difference", true)]
    [InlineData("equivalent", false)]
    public void Twin_statements_without_different_values_are_equivalent(string comparison, bool reported)
    {
        fixture.SetCantonCondition("Erfundene Bedingung, gleich lautend.", comparison);
        fixture.AddFederalCondition("Erfundene Bedingung, gleich lautend.", comparison);

        if (reported)
        {
            HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/comparison", "Die Angabe lautet gleich wie /deductions/0/conditions/2 für «ch», und kein Wert weicht ab; sie ist gleichwertig (comparison: equivalent).");
            HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/2/comparison", "Die Angabe lautet gleich wie /deductions/0/conditions/1 für «be», und kein Wert weicht ab");
            Assert.Equal(2, Validate(fixture).Issues.Count);
        }
        else
        {
            Valid(fixture);
        }
    }

    /// <summary>Ein leerer Wert weicht nicht ab: Testabzug, Altersgrenze beim Kanton leer, beim Bund erfasst.</summary>
    [Theory]
    [InlineData("difference", true)]
    [InlineData("equivalent", false)]
    public void Empty_values_do_not_count_as_different(string comparison, bool reported)
    {
        fixture.Replace(Deductions, "parameters: [testabzug.max, testabzug.stichtag]", "parameters: [testabzug.max, testabzug.stichtag, testabzug.alter]");
        fixture.Replace(Deductions, "parameters: [testabzug.max]", "parameters: [testabzug.max, testabzug.alter]");
        fixture.Append("parameters.ch.yaml", "  - key: testabzug.alter\n    kind: age_limit\n    unit: years\n    scope: child\n    value: 18\n    source: ch-test-kreisschreiben\n    locator: \"Ziffer 4\"\n    verified: null");
        fixture.SetCantonCondition("Ab {be:testabzug.alter} Jahren.", comparison);
        fixture.AddFederalCondition("Ab {ch:testabzug.alter} Jahren.", comparison);

        if (reported)
        {
            HasIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/0/conditions/1/comparison", "und kein Wert weicht ab; sie ist gleichwertig (comparison: equivalent).");
        }
        else
        {
            Valid(fixture);
        }
    }

    /// <summary>Posten einer Checkliste für Kanton und Bund, der nur für den Kanton gilt, braucht die Kennzeichnung wie eine Bedingung.</summary>
    [Fact]
    public void Narrower_checklist_item_needs_a_comparison()
    {
        fixture.AddConfederationToChecklist();

        SingleIssue(fixture, CatalogIssueCode.Content, Deductions, "/deductions/1/items/0", "Die Angabe gilt nur für «be»; comparison fehlt: difference, one_sided oder equivalent.");
    }
}
