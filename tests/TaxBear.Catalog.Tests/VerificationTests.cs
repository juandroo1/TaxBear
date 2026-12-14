using TaxBear.Catalog.Fingerprints;
using TaxBear.Tests.Shared;

using static TaxBear.Catalog.Tests.CatalogAssert;

namespace TaxBear.Catalog.Tests;

/// <summary>
/// Verifizierungsvermerke (AK-6.2, AK-6.4): gültig nur mit passendem Fingerprint, mit Wert und mit einem Datum zwischen
/// dem Abruf der Quellen und heute; ein Abzug ist öffentlich, wenn er und alle seine Parameter verifiziert sind.
/// </summary>
public sealed class VerificationTests : IDisposable
{
    private const string Federal = "parameters.ch.yaml";
    private const string Canton = "parameters.be.yaml";
    private const string Deductions = "deductions.yaml";

    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Matching_fingerprint_verifies_the_parameter()
    {
        VerifyFederalParameter();

        Valid(fixture);
        Assert.Equal(VerificationState.Verified, Entry(EntryFingerprint.ParameterType, "ch", "testabzug.max").State);
    }

    /// <summary>AK-6.4: Ändern sich Wert, Quelle oder Fundstelle, verfällt die Verifizierung.</summary>
    [Theory]
    [InlineData(Federal, "value: 0.7", "value: 0.8")]
    [InlineData(Federal, "locator: \"Ziffer 3\"", "locator: \"Ziffer 4\"")]
    [InlineData(Federal, "scope: person", "scope: household")]
    [InlineData(Federal, "kind: cap", "kind: flat")]
    [InlineData(Federal, "    verified:", "    note: \"Neu.\"\n    verified:")]
    [InlineData("sources.yaml", "3333333333333333333333333333333333333333333333333333333333333333", "5555555555555555555555555555555555555555555555555555555555555555")]
    [InlineData("sources.yaml", "url: https://example.invalid/kreisschreiben.pdf", "url: https://example.invalid/kreisschreiben-2.pdf")]
    public void Changes_invalidate_the_verification(string file, string old, string replacement)
    {
        VerifyFederalParameter();
        fixture.Replace(file, old, replacement);

        SingleIssue(
            fixture,
            CatalogIssueCode.Verification,
            Federal,
            "/parameters/0/verified/fingerprint",
            "Die Verifizierung ist ungültig: Der Eintrag oder eine seiner Quellen hat sich seit der Prüfung geändert. Nach erneuter Prüfung den neuen Fingerprint mit «catalog fingerprint 2099 ch testabzug.max» holen.");
        Assert.Equal(VerificationState.Invalid, Entry(EntryFingerprint.ParameterType, "ch", "testabzug.max").State);
    }

    [Fact]
    public void Changes_elsewhere_keep_the_verification()
    {
        VerifyFederalParameter();
        fixture.Replace("sources.yaml", "2222222222222222222222222222222222222222222222222222222222222222", "6666666666666666666666666666666666666666666666666666666666666666");
        fixture.Replace(Canton, "value: 1000", "value: 1100");
        fixture.Replace(Deductions, "summary: { de: \"Erfundener Abzug.\" }", "summary: { de: \"Geänderter Abzug.\" }");

        Valid(fixture);
    }

    [Fact]
    public void Formatting_comments_and_order_do_not_count()
    {
        var fingerprint = Entry(EntryFingerprint.ParameterType, "ch", "testabzug.max").Fingerprint!.Value;
        fixture.Write(
            Federal,
            $$"""
            # Anders geschrieben, gleicher Inhalt
            parameters:
              - { verified: { by: sandro, at: 2099-06-30, fingerprint: "{{fingerprint}}" }, locator: Ziffer 3, source: "ch-test-kreisschreiben",
                  value: 0.70, scope: person, unit: CHF, kind: "cap", key: testabzug.max }
            """);

        Valid(fixture);
    }

    [Fact]
    public void Parameter_without_value_cannot_be_verified()
    {
        var fingerprint = Entry(EntryFingerprint.ParameterType, "be", "testabzug.alter").Fingerprint!.Value;
        fixture.Replace(Canton, "locator: \"Ziffer 2\"\n    verified: null", $"locator: \"Ziffer 2\"\n    verified: {{ by: sandro, at: 2099-06-30, fingerprint: \"{fingerprint}\" }}");

        SingleIssue(fixture, CatalogIssueCode.Verification, Canton, "/parameters/2/verified", "Ein Parameter ohne Wert kann nicht verifiziert sein.");
    }

    [Theory]
    [InlineData("2099-07-02", "Das Datum der Verifizierung 2099-07-02 liegt in der Zukunft.")]
    [InlineData("2099-02-30", "2099-02-30 ist kein gültiges Datum.")]
    [InlineData("2098-12-19", "Das Datum der Verifizierung 2098-12-19 liegt vor dem Abruf der Quelle «ch-test-kreisschreiben» am 2098-12-20.")]
    public void Verification_date_lies_between_retrieval_and_today(string date, string message)
    {
        VerifyFederalParameter(date);

        SingleIssue(fixture, CatalogIssueCode.Verification, Federal, "/parameters/0/verified/at", message);
    }

    [Theory]
    [InlineData("2098-12-20")]
    [InlineData("2099-07-01")]
    public void Verification_on_the_retrieval_day_or_tomorrow_is_valid(string date)
    {
        VerifyFederalParameter(date);

        Valid(fixture);
    }

    [Fact]
    public void Verification_with_a_source_outside_the_register_is_invalid()
    {
        VerifyFederalParameter();
        fixture.Replace(Federal, "source: ch-test-kreisschreiben", "source: ch-test-unbekannt");

        SingleIssue(fixture, CatalogIssueCode.Content, Federal, "/parameters/0/source", "steht nicht im Register 2099");
        var entry = Entry(EntryFingerprint.ParameterType, "ch", "testabzug.max");
        Assert.Null(entry.Fingerprint);
        Assert.Equal(VerificationState.Invalid, entry.State);
    }

    [Fact]
    public void Verification_needs_person_date_and_fingerprint()
    {
        fixture.Replace(Federal, "verified: null", "verified: { by: Sandro, at: 2099-06-30 }");

        var issues = Validate(fixture).Issues;

        Assert.Contains(issues, issue => issue.Pointer == "/parameters/0/verified" && issue.Message == "Das Pflichtfeld «fingerprint» fehlt.");
        Assert.Contains(issues, issue => issue.Pointer == "/parameters/0/verified/by" && issue.Message.Contains("Kürzel der prüfenden Person", StringComparison.Ordinal));
    }

    /// <summary>Jede Änderung an den Angaben eines Abzugs verfällt seine Verifizierung, auch an Text und Quellen eines Tipps (Task 4.1b).</summary>
    [Theory]
    [InlineData("documents:\n      - text: { de: \"Erfundener Beleg.\" }", "documents:\n      - text: { de: \"Anderer Beleg.\" }")]
    [InlineData("text: { de: \"Erfundener Tipp.\" }", "text: { de: \"Anderer Tipp.\" }")]
    [InlineData("locator: \"Ziffer 32\"", "locator: \"Ziffer 33\"")]
    public void Changed_deduction_text_invalidates_its_verification(string old, string replacement)
    {
        VerifyDeduction();
        fixture.Replace(Deductions, old, replacement);

        SingleIssue(fixture, CatalogIssueCode.Verification, Deductions, "/deductions/0/verified/fingerprint", "«catalog fingerprint 2099 deduction testabzug»");
    }

    /// <summary>AK-6.2: Die App zeigt nur Abzüge, deren Angaben und Parameter alle verifiziert sind.</summary>
    [Fact]
    public void Deduction_is_public_only_with_all_its_parameters_verified()
    {
        VerifyDeduction();
        Assert.Equal(0, Year().PublicDeductions);

        VerifyCantonParameter("note: \"Erfundener Wert.\"", "testabzug.max");
        VerifyCantonParameter("locator: \"S. 2\"", "testabzug.stichtag");
        Assert.Equal(0, Year().PublicDeductions);

        VerifyFederalParameter();
        Valid(fixture);
        Assert.Equal(1, Year().PublicDeductions);
    }

    private CatalogYearResult Year() => Assert.Single(Validate(fixture).Years);

    private VerifiableEntry Entry(string type, string? jurisdiction, string id) =>
        Year().Entries.Single(entry => entry.Type == type && entry.Jurisdiction == jurisdiction && entry.Id == id);

    private void VerifyFederalParameter(string date = "2099-06-30")
    {
        var fingerprint = Entry(EntryFingerprint.ParameterType, "ch", "testabzug.max").Fingerprint!.Value;
        fixture.Replace(Federal, "verified: null", $"verified: {{ by: sandro, at: {date}, fingerprint: \"{fingerprint}\" }}");
    }

    private void VerifyCantonParameter(string lineBefore, string key)
    {
        var fingerprint = Entry(EntryFingerprint.ParameterType, "be", key).Fingerprint!.Value;
        fixture.Replace(Canton, $"{lineBefore}\n    verified: null", $"{lineBefore}\n    verified: {{ by: sandro, at: 2099-06-30, fingerprint: \"{fingerprint}\" }}");
    }

    private void VerifyDeduction()
    {
        var fingerprint = Entry(EntryFingerprint.DeductionType, null, "testabzug").Fingerprint!.Value;
        fixture.Replace(
            Deductions,
            "note: \"Erfundener Abzug für die Tests.\"\n    verified: null",
            $"note: \"Erfundener Abzug für die Tests.\"\n    verified: {{ by: sandro, at: 2099-06-30, fingerprint: \"{fingerprint}\" }}");
    }
}
