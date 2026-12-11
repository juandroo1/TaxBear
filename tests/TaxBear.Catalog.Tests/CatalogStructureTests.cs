using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>Ordner, Dateien und <c>catalog.yaml</c> eines Steuerjahrs (Task 1.5, plan.md, Abschnitt 3).</summary>
public sealed class CatalogStructureTests : IDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Test_catalog_is_valid_and_read_completely()
    {
        var result = Validate(fixture);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Issues));
        var year = Assert.Single(result.Years);
        Assert.Equal(CatalogFixture.Year, year.TaxYear);
        Assert.Equal("draft", year.Catalog?.Status);
        Assert.Equal(3, year.Sources?.Sources.Count);
        Assert.Equal(["be", "ch"], year.Parameters.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(2, year.Deductions?.Deductions.Count);
        Assert.Equal(6, year.Questions?.Questions.Count);
        Assert.Equal(
            [
                "parameter be testabzug.max", "parameter be testabzug.stichtag", "parameter be testabzug.alter",
                "parameter be testabzug.anzahl", "parameter ch testabzug.max", "deduction - testabzug", "deduction - test-checkliste",
            ],
            year.Entries.Select(entry => $"{entry.Type} {entry.Jurisdiction ?? "-"} {entry.Id}"));
        Assert.All(year.Entries, entry =>
        {
            Assert.Equal(VerificationState.Unverified, entry.State);
            Assert.NotNull(entry.Fingerprint);
            Assert.True(entry.Line > 0);
        });
        Assert.Equal(0, year.PublicDeductions);
    }

    [Theory]
    [InlineData("catalog.yaml")]
    [InlineData("sources.yaml")]
    [InlineData("parameters.be.yaml")]
    [InlineData("parameters.ch.yaml")]
    [InlineData("deductions.yaml")]
    [InlineData("questions.yaml")]
    public void Missing_file_is_reported(string file)
    {
        fixture.Delete(file);

        SingleIssue(fixture, CatalogIssueCode.Structure, file, string.Empty, "Die Datei fehlt.");
    }

    [Fact]
    public void Unknown_file_is_reported()
    {
        fixture.Write("notizen.txt", "Entwurf");

        SingleIssue(fixture, CatalogIssueCode.Structure, "notizen.txt", string.Empty, "Unbekannte Datei");
    }

    [Fact]
    public void Subfolder_is_reported()
    {
        Directory.CreateDirectory(Path.Combine(fixture.YearDirectory, "alt"));

        SingleIssue(fixture, CatalogIssueCode.Structure, "alt", string.Empty, "Unterordner sind im Ordner eines Steuerjahrs nicht vorgesehen.");
    }

    [Fact]
    public void Parameters_need_a_jurisdiction_of_the_catalog()
    {
        fixture.Write("parameters.zh.yaml", "parameters: []");

        SingleIssue(fixture, CatalogIssueCode.Structure, "parameters.zh.yaml", string.Empty, "Die Steuerhoheit «zh» fehlt in catalog.yaml.");
    }

    [Fact]
    public void Syntax_error_is_reported_with_its_position()
    {
        fixture.Write("deductions.yaml", "deductions:\n  - id: [testabzug");

        var issue = Assert.Single(Validate(fixture).Issues);
        Assert.Equal((CatalogIssueCode.Syntax, "2099/deductions.yaml"), (issue.Code, issue.File));
        Assert.True(issue.Line > 0, issue.ToString());
        Assert.StartsWith("YAML-Syntaxfehler", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_entry_in_the_catalog_folder_is_reported()
    {
        File.WriteAllText(Path.Combine(fixture.Directory, "liesmich.md"), "Notiz");
        Directory.CreateDirectory(Path.Combine(fixture.Directory, "entwurf"));

        var issues = Validate(fixture).Issues;

        Assert.Equal(["entwurf", "liesmich.md"], issues.Select(issue => issue.File));
        Assert.All(issues, issue => Assert.Equal(CatalogIssueCode.Structure, issue.Code));
    }

    [Fact]
    public void Schemas_folder_is_skipped()
    {
        var schemas = Directory.CreateDirectory(Path.Combine(fixture.Directory, CatalogValidator.SchemasFolder));
        File.WriteAllText(Path.Combine(schemas.FullName, "catalog.schema.json"), "{}");

        Valid(fixture);
    }

    [Fact]
    public void Catalog_needs_a_tax_year()
    {
        Directory.Delete(fixture.YearDirectory, recursive: true);

        var issue = Assert.Single(Validate(fixture).Issues);
        Assert.Equal("Der Katalog enthält kein Steuerjahr.", issue.Message);
    }

    [Fact]
    public void Missing_catalog_folder_is_reported()
    {
        var issue = Assert.Single(CatalogValidator.Validate(Path.Combine(fixture.Directory, "fehlt"), CatalogFixture.Today).Issues);

        Assert.Equal(CatalogIssueCode.Structure, issue.Code);
        Assert.Contains("fehlt", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Catalog_belongs_to_its_folder()
    {
        fixture.Replace("catalog.yaml", "tax_year: 2099", "tax_year: 2098");

        SingleIssue(fixture, CatalogIssueCode.Content, "catalog.yaml", "/tax_year", "Das Steuerjahr 2098 passt nicht zum Ordner 2099.");
    }

    [Fact]
    public void Catalog_is_for_natural_persons()
    {
        fixture.Replace("catalog.yaml", "taxpayer_kind: natural_person", "taxpayer_kind: legal_person");

        SingleIssue(fixture, CatalogIssueCode.Schema, "catalog.yaml", "/taxpayer_kind", "Der Wert muss «natural_person» sein, nicht «legal_person».");
    }

    [Fact]
    public void Published_catalog_needs_a_publication_date()
    {
        fixture.Replace("catalog.yaml", "status: draft", "status: published");

        SingleIssue(fixture, CatalogIssueCode.Content, "catalog.yaml", string.Empty, "Ein veröffentlichter Katalog braucht ein Veröffentlichungsdatum (published_on).");
    }

    [Theory]
    [InlineData("2099-06-30")]
    [InlineData("2099-07-01")]
    public void Published_catalog_is_valid_up_to_tomorrow(string date)
    {
        fixture.Replace("catalog.yaml", "status: draft", $"status: published\npublished_on: {date}");

        Valid(fixture);
    }

    [Theory]
    [InlineData("2099-07-02", "Das Veröffentlichungsdatum 2099-07-02 liegt in der Zukunft.")]
    [InlineData("2099-02-30", "2099-02-30 ist kein gültiges Datum.")]
    public void Publication_date_must_be_valid(string date, string message)
    {
        fixture.Replace("catalog.yaml", "status: draft", $"status: published\npublished_on: {date}");

        SingleIssue(fixture, CatalogIssueCode.Content, "catalog.yaml", "/published_on", message);
    }

    [Fact]
    public void Draft_has_no_publication_date()
    {
        fixture.Replace("catalog.yaml", "status: draft", "status: draft\npublished_on: 2099-06-30");

        SingleIssue(fixture, CatalogIssueCode.Content, "catalog.yaml", "/published_on", "Ein Entwurf hat kein Veröffentlichungsdatum");
    }

    [Fact]
    public void Catalog_needs_a_jurisdiction()
    {
        fixture.Write("catalog.yaml", "tax_year: 2099\nstatus: draft\ntaxpayer_kind: natural_person\njurisdictions: {}");

        var issues = Validate(fixture).Issues;

        Assert.Contains(issues, issue => issue.Pointer == "/jurisdictions" && issue.Message == "Hier braucht es mindestens ein Feld.");
    }
}
