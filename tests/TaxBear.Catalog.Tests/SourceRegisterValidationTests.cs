using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Prüfungen des Quellenregisters <c>sources.yaml</c> (Task 1.1, seit Task 1.5 im Lader). Quellen im Testkatalog:
/// 0 be-test-wegleitung, 1 be-test-merkblatt, 2 ch-test-kreisschreiben.
/// </summary>
public sealed class SourceRegisterValidationTests : IDisposable
{
    private const string Register = "sources.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Register_belongs_to_its_tax_year()
    {
        fixture.Replace(Register, "tax_year: 2099", "tax_year: 2098");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/tax_year", "Das Steuerjahr 2098 passt nicht zum Ordner 2099.");
    }

    [Fact]
    public void Register_needs_at_least_one_source()
    {
        fixture.Write(Register, "tax_year: 2099\nsources: []");

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources", "Die Liste braucht mindestens einen Eintrag.");
    }

    [Fact]
    public void Jurisdiction_must_be_part_of_the_catalog()
    {
        fixture.Replace(Register, "jurisdictions: [be]", "jurisdictions: [be, zh]");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/1/jurisdictions", "Die Steuerhoheit «zh» fehlt in catalog.yaml.");
    }

    [Fact]
    public void Kind_must_be_known()
    {
        fixture.Replace(Register, "kind: merkblatt", "kind: broschuere");

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources/1/kind", "Der Wert «broschuere» ist nicht erlaubt. Erlaubt: «infoblatt»");
    }

    [Fact]
    public void Url_must_use_https()
    {
        fixture.Replace(Register, "url: https://example.invalid/merkblatt.html", "url: http://example.invalid/merkblatt.html");

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources/1/url", "hat nicht die erwartete Form");
    }

    [Theory]
    [InlineData("2099-02-30", "2099-02-30 ist kein gültiges Datum.")]
    [InlineData("2099-07-02", "Das Abrufdatum 2099-07-02 liegt in der Zukunft oder vor 2098.")]
    [InlineData("2097-12-31", "Das Abrufdatum 2097-12-31 liegt in der Zukunft oder vor 2098.")]
    public void Retrieval_date_must_be_valid_and_fit_the_tax_year(string retrieved, string message)
    {
        fixture.Replace(Register, "retrieved: 2099-02-01", $"retrieved: {retrieved}");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/1/retrieved", message);
    }

    [Fact]
    public void Retrieval_date_may_be_tomorrow()
    {
        fixture.Replace(Register, "retrieved: 2099-02-01", "retrieved: 2099-07-01");

        Valid(fixture);
    }

    [Fact]
    public void Archive_file_is_named_after_the_source()
    {
        fixture.Replace(Register, "archive_file: be-test-merkblatt.html", "archive_file: be-test-merkblatt.pdf");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/1/archive_file", "Die Archivdatei muss be-test-merkblatt.html heissen.");
    }

    /// <summary>Bildschirmfotos einer Anwendung liegen als ZIP-Datei im Archiv (Task 7.6).</summary>
    [Fact]
    public void Archive_of_an_application_is_a_zip_file()
    {
        fixture.Replace(Register, "archive_file: be-test-taxme.zip", "archive_file: be-test-taxme.pdf");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/3/archive_file", "Die Archivdatei muss be-test-taxme.zip heissen.");
    }

    [Theory]
    [InlineData("kind: anwendung", "kind: programm", "/sources/3/kind")]
    [InlineData("media_type: application/zip", "media_type: application/x-zip", "/sources/3/media_type")]
    [InlineData("archive_file: be-test-taxme.zip", "archive_file: be-test-taxme.7z", "/sources/3/archive_file")]
    public void Application_kind_media_type_and_archive_are_known(string old, string replacement, string pointer)
    {
        fixture.Replace(Register, old, replacement);

        Assert.Equal([(CatalogIssueCode.Schema, pointer)], Validate(fixture).Issues.Select(issue => (issue.Code, issue.Pointer)));
    }

    [Fact]
    public void Checksum_is_lowercase_hex()
    {
        fixture.Replace(Register, "2222222222222222222222222222222222222222222222222222222222222222", new string('A', 64));

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources/1/sha256", "hat nicht die erwartete Form");
    }

    [Fact]
    public void Source_without_web_archive_link_needs_a_note()
    {
        fixture.Replace(Register, "    archive_note: \"Kein Snapshot des Merkblatts, erfunden für den Test.\"\n", string.Empty);

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/1", "Ohne Web-Archiv-Link braucht es einen Vermerk (archive_note).");
    }

    [Fact]
    public void Source_with_web_archive_link_has_no_note()
    {
        fixture.Replace(Register, "    topics: [abzuege]\n  - id: be-test-merkblatt", "    archive_note: \"Doppelt.\"\n    topics: [abzuege]\n  - id: be-test-merkblatt");

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/0/archive_note", "Ein Vermerk (archive_note) steht nur bei Quellen ohne Web-Archiv-Link.");
    }

    [Theory]
    [InlineData("https://web.archive.org/web/20990115120000/https://example.invalid/anders.pdf")]
    [InlineData("https://web.archive.org/web/20991315120000/https://example.invalid/wegleitung.pdf")]
    public void Web_archive_link_points_to_the_source(string link)
    {
        fixture.Replace(Register, "https://web.archive.org/web/20990115120000/https://example.invalid/wegleitung.pdf", link);

        SingleIssue(fixture, CatalogIssueCode.Content, Register, "/sources/0/archive_url", "https://web.archive.org/web/<Zeitstempel>/<URL der Quelle>");
    }

    [Fact]
    public void Topics_do_not_repeat()
    {
        fixture.Replace(Register, "topics: [abzuege, test-thema]", "topics: [abzuege, abzuege]");

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources/1/topics", "Die Liste enthält einen Eintrag mehrfach.");
    }

    [Fact]
    public void Note_is_not_blank()
    {
        fixture.Replace(Register, "note: \"Erfundene Quelle.\"", "note: \" \"");

        SingleIssue(fixture, CatalogIssueCode.Schema, Register, "/sources/1/note", "hat nicht die erwartete Form: Text, nicht leer");
    }

    [Theory]
    [InlineData("url: https://example.invalid/kreisschreiben.pdf", "url: https://example.invalid/wegleitung.pdf", "url")]
    [InlineData("3333333333333333333333333333333333333333333333333333333333333333", "1111111111111111111111111111111111111111111111111111111111111111", "sha256")]
    public void Url_and_checksum_do_not_repeat(string old, string replacement, string field)
    {
        fixture.Replace(Register, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Content, Register, $"/sources/2/{field}", "Der Wert kommt mehrfach vor, zuerst bei der Quelle «be-test-wegleitung».");
    }

    [Fact]
    public void Ids_and_archive_files_do_not_repeat()
    {
        fixture.Append(
            Register,
            """
              - id: be-test-merkblatt
                title: "Zweites Testmerkblatt"
                publisher: "Testverwaltung"
                jurisdictions: [be]
                kind: merkblatt
                version: "Fassung 2099"
                url: https://example.invalid/merkblatt-2.html
                retrieved: 2099-02-01
                media_type: text/html
                size: 2000
                sha256: "4444444444444444444444444444444444444444444444444444444444444444"
                archive_file: be-test-merkblatt.html
                archive_url: null
                archive_note: "Erfunden für den Test."
                topics: [abzuege]
            """);

        var issues = Validate(fixture).Issues;

        Assert.Equal(
            ["/sources/4/id", "/sources/4/archive_file"],
            issues.Select(issue => issue.Pointer));
        Assert.All(issues, issue => Assert.Contains("zuerst bei der Quelle «be-test-merkblatt»", issue.Message, StringComparison.Ordinal));
    }
}
