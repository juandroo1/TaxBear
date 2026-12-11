using System.Globalization;

using TaxBear.Tests.Shared;

namespace TaxBear.Catalog.Tests;

/// <summary>Prüft den Testkatalog 2099 und vergleicht die gemeldeten Fehler.</summary>
internal static class CatalogAssert
{
    private static readonly string Folder = CatalogFixture.Year.ToString(CultureInfo.InvariantCulture);

    public static CatalogValidationResult Validate(CatalogFixture fixture) =>
        CatalogValidator.Validate(fixture.Directory, CatalogFixture.Today);

    public static void Valid(CatalogFixture fixture)
    {
        var issues = Validate(fixture).Issues;

        Assert.True(issues.Count == 0, string.Join(Environment.NewLine, issues));
    }

    /// <summary>Genau ein Fehler: Art, Datei im Steuerjahr 2099, Stelle und ein Teil der Meldung.</summary>
    public static CatalogIssue SingleIssue(CatalogFixture fixture, CatalogIssueCode code, string file, string pointer, string message)
    {
        var issues = Validate(fixture).Issues;

        Assert.True(issues.Count == 1, $"Erwartet: genau ein Fehler. Gemeldet:{Environment.NewLine}{string.Join(Environment.NewLine, issues)}");
        var issue = issues[0];
        Assert.Equal((code, $"{Folder}/{file}", pointer), (issue.Code, issue.File, issue.Pointer));
        Assert.Contains(message, issue.Message, StringComparison.Ordinal);
        return issue;
    }

    /// <summary>Unter den Fehlern ist einer mit Art, Datei, Stelle und Text; für Änderungen mit Folgefehlern.</summary>
    public static void HasIssue(CatalogFixture fixture, CatalogIssueCode code, string file, string pointer, string message)
    {
        var issues = Validate(fixture).Issues;

        Assert.True(
            issues.Any(issue =>
                issue.Code == code
                && issue.File == $"{Folder}/{file}"
                && issue.Pointer == pointer
                && issue.Message.Contains(message, StringComparison.Ordinal)),
            $"Erwartet: {code} in {file} bei {pointer} mit «{message}». Gemeldet:{Environment.NewLine}{string.Join(Environment.NewLine, issues)}");
    }
}
