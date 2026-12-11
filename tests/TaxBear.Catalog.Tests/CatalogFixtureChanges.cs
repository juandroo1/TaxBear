using TaxBear.Tests.Shared;

namespace TaxBear.Catalog.Tests;

/// <summary>Wiederkehrende Änderungen am Testkatalog 2099 für die Tests der Abzüge, der Kennzeichnung und des Vermerks.</summary>
internal static class CatalogFixtureChanges
{
    private const string Deductions = "deductions.yaml";

    /// <summary>Die Testcheckliste gilt danach auch für den Bund; ihr Posten weiterhin nur für den Kanton.</summary>
    public static void AddConfederationToChecklist(this CatalogFixture fixture) =>
        fixture.Replace(
            Deductions,
            "{ source: be-test-wegleitung, locator: \"S. 23\" }",
            "{ source: be-test-wegleitung, locator: \"S. 23\" }\n      ch:\n        tax_kinds: [income]\n        automatic: false\n        sources:\n          - { source: ch-test-kreisschreiben, locator: \"Ziffer 32\" }");

    /// <summary>
    /// Die Testcheckliste gilt danach für Kanton und Bund, ihr Posten ebenso; Posten, Einzelangabe und Beleg des Postens
    /// nennen die Testwegleitung, die das Register für beide führt.
    /// </summary>
    public static void ChecklistForCantonAndConfederation(this CatalogFixture fixture)
    {
        fixture.AddConfederationToChecklist();
        fixture.Replace(Deductions, "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be]", "text: { de: \"Erfundener Posten.\" }\n        jurisdictions: [be, ch]");
        fixture.Replace(Deductions, "{ source: be-test-merkblatt, locator: \"Ziffer 13\" }", "{ source: be-test-wegleitung, locator: \"Ziffer 13\" }");
        fixture.Replace(Deductions, "{ source: be-test-merkblatt, locator: \"Ziffer 15\" }", "{ source: be-test-wegleitung, locator: \"Ziffer 15\" }");
    }

    /// <summary>Text und Kennzeichnung der Bedingung 1 des Testabzugs, die nur für den Kanton gilt.</summary>
    public static void SetCantonCondition(this CatalogFixture fixture, string text, string comparison)
    {
        fixture.Replace(Deductions, "{ de: \"Erfundene Bedingung nur Kanton.\" }", $"{{ de: \"{text}\" }}");
        fixture.Replace(Deductions, "comparison: one_sided", $"comparison: {comparison}");
    }

    /// <summary>Neue Bedingung 2 des Testabzugs, nur für den Bund, direkt nach der Bedingung 1.</summary>
    public static void AddFederalCondition(this CatalogFixture fixture, string text, string comparison) =>
        fixture.Replace(
            Deductions,
            "{ source: be-test-merkblatt, locator: \"Ziffer 12\" }\n",
            $"{{ source: be-test-merkblatt, locator: \"Ziffer 12\" }}\n      - text: {{ de: \"{text}\" }}\n        jurisdictions: [ch]\n        comparison: {comparison}\n        sources:\n          - {{ source: ch-test-kreisschreiben, locator: \"Ziffer 33\" }}\n");
}
