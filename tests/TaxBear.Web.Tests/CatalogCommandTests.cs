using System.Text.RegularExpressions;

using TaxBear.Tests.Shared;
using TaxBear.Web.Cli;

namespace TaxBear.Web.Tests;

/// <summary>CLI-Befehle <c>catalog validate</c> und <c>catalog fingerprint</c> (Task 1.5) mit dem Testkatalog 2099.</summary>
public sealed partial class CatalogCommandTests : IDisposable
{
    private readonly CatalogFixture fixture = CatalogFixture.Create();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Validate_reports_a_valid_catalog()
    {
        var (exitCode, output) = Run("validate");

        Assert.Equal(0, exitCode);
        Assert.Contains("Steuerjahr 2099 (Entwurf): 3 Quellen, Parameter be 4, ch 1, 2 Abzüge, 3 Fragekarten, 6 Fragen", output, StringComparison.Ordinal);
        Assert.Contains("verifiziert: 0 von 5 Parametern, 0 von 2 Abzügen; öffentlich sichtbar: 0 Abzüge", output, StringComparison.Ordinal);
        Assert.EndsWith("Keine Fehler." + Environment.NewLine, output, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_lists_errors_with_file_and_line()
    {
        fixture.Replace("parameters.ch.yaml", "kind: cap", "kind: kap");

        var (exitCode, output) = Run("validate");

        Assert.Equal(1, exitCode);
        Assert.Contains("2099/parameters.ch.yaml:3:5: /parameters/0/kind: Der Wert «kap» ist nicht erlaubt.", output, StringComparison.Ordinal);
        Assert.EndsWith("1 Fehler." + Environment.NewLine, output, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_reports_a_missing_catalog_folder()
    {
        using var output = new StringWriter();

        var exitCode = CatalogCommand.Run(["validate", "--catalog-dir", Path.Combine(fixture.Directory, "fehlt")], output, CatalogFixture.Today);

        Assert.Equal(1, exitCode);
        Assert.Contains("fehlt", output.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Ohne <c>--catalog-dir</c> prüft der Befehl den Katalog neben der App, wie im Image unter /app/catalog.</summary>
    [Fact]
    public void Validate_checks_the_catalog_shipped_with_the_app()
    {
        using var output = new StringWriter();

        var exitCode = CatalogCommand.Run(["validate"], output);

        Assert.True(exitCode == 0, output.ToString());
        Assert.Contains(Path.Combine(AppContext.BaseDirectory, "catalog"), output.ToString(), StringComparison.Ordinal);
        Assert.Contains("Steuerjahr 2026 (", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("Steuerjahr 2027 (", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Fingerprint_shows_what_was_checked()
    {
        var (exitCode, output) = Run("fingerprint", "2099", "ch", "testabzug.max");

        Assert.Equal(0, exitCode);
        Assert.Contains("Steuerjahr 2099, Parameter ch:testabzug.max (2099/parameters.ch.yaml, Zeile 2)", output, StringComparison.Ordinal);
        Assert.Contains("ch-test-kreisschreiben: Testkreisschreiben (Nr. 99)", output, StringComparison.Ordinal);
        Assert.Contains("https://example.invalid/kreisschreiben.pdf", output, StringComparison.Ordinal);
        Assert.Contains("SHA-256 3333333333333333333333333333333333333333333333333333333333333333, abgerufen 2098-12-20", output, StringComparison.Ordinal);
        Assert.Contains("\"value\":0.7", output, StringComparison.Ordinal);
        Assert.Matches(FingerprintLine(), output);
        Assert.Contains("Verifizierung: keine", output, StringComparison.Ordinal);
    }

    /// <summary>Was der Befehl vorschlägt, macht den Eintrag nach dem Eintragen gültig verifiziert.</summary>
    [Fact]
    public void Suggested_verification_is_accepted()
    {
        var (_, output) = Run("fingerprint", "2099", "ch", "testabzug.max");
        var suggestion = Suggestion().Match(output);
        Assert.True(suggestion.Success, output);

        fixture.Replace("parameters.ch.yaml", "verified: null", suggestion.Groups["verified"].Value);
        var (exitCode, validation) = Run("validate");

        Assert.Equal(0, exitCode);
        Assert.Contains("verifiziert: 1 von 5 Parametern", validation, StringComparison.Ordinal);
    }

    [Fact]
    public void Fingerprint_of_a_deduction_lists_all_its_sources()
    {
        var (exitCode, output) = Run("fingerprint", "2099", "deduction", "testabzug");

        Assert.Equal(0, exitCode);
        Assert.Contains("Steuerjahr 2099, Abzug testabzug (2099/deductions.yaml", output, StringComparison.Ordinal);
        Assert.Contains("  be-test-merkblatt: ", output, StringComparison.Ordinal);
        Assert.Contains("  be-test-wegleitung: ", output, StringComparison.Ordinal);
        Assert.Contains("  ch-test-kreisschreiben: ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Parameter_without_value_gets_no_suggestion()
    {
        var (exitCode, output) = Run("fingerprint", "2099", "be", "testabzug.alter");

        Assert.Equal(1, exitCode);
        Assert.Contains("Der Parameter hat noch keinen Wert.", output, StringComparison.Ordinal);
        Assert.DoesNotMatch(Suggestion(), output);
    }

    [Theory]
    [InlineData("2099", "be", "gibt.es_nicht", "Den Parameter be:gibt.es_nicht gibt es im Steuerjahr 2099 nicht.")]
    [InlineData("2098", "deduction", "testabzug", "Den Abzug testabzug gibt es im Steuerjahr 2098 nicht.")]
    public void Unknown_entry_is_reported(string year, string kind, string id, string message)
    {
        var (exitCode, output) = Run("fingerprint", year, kind, id);

        Assert.Equal(1, exitCode);
        Assert.Contains(message, output, StringComparison.Ordinal);
    }

    [Fact]
    public void Catalog_errors_come_first()
    {
        fixture.Write("notizen.txt", "Entwurf");

        var (exitCode, output) = Run("fingerprint", "2099", "ch", "testabzug.max");

        Assert.Equal(1, exitCode);
        Assert.Contains("2099/notizen.txt: Unbekannte Datei", output, StringComparison.Ordinal);
        Assert.Contains("Zuerst die Fehler beheben, dann den Fingerprint holen.", output, StringComparison.Ordinal);
    }

    /// <summary>Eine abgelaufene Verifizierung ist genau der Fall, für den es den neuen Fingerprint braucht.</summary>
    [Fact]
    public void Expired_verification_does_not_block_the_fingerprint()
    {
        fixture.Replace("parameters.ch.yaml", "verified: null", $"verified: {{ by: sandro, at: 2099-06-30, fingerprint: \"{new string('0', 64)}\" }}");

        var (exitCode, output) = Run("fingerprint", "2099", "ch", "testabzug.max");

        Assert.Equal(0, exitCode);
        Assert.Contains("Verifizierung: ungültig, siehe catalog validate", output, StringComparison.Ordinal);
        Assert.Matches(Suggestion(), output);
    }

    [Theory]
    [InlineData]
    [InlineData("unbekannt")]
    [InlineData("validate", "zusätzlich")]
    [InlineData("validate", "--catalog-dir")]
    [InlineData("fingerprint", "2099", "ch")]
    [InlineData("fingerprint", "neunundneunzig", "ch", "testabzug.max")]
    [InlineData("fingerprint", "2099", "abzug", "testabzug")]
    public void Wrong_usage_shows_the_usage(params string[] args)
    {
        using var output = new StringWriter();

        var exitCode = CatalogCommand.Run(args, output, CatalogFixture.Today);

        Assert.Equal(2, exitCode);
        Assert.Contains("Aufruf:", output.ToString(), StringComparison.Ordinal);
    }

    private (int ExitCode, string Output) Run(params string[] args)
    {
        using var output = new StringWriter();
        var exitCode = CatalogCommand.Run([.. args, "--catalog-dir", fixture.Directory], output, CatalogFixture.Today);
        return (exitCode, output.ToString());
    }

    [GeneratedRegex("^Fingerprint: [0-9a-f]{64}\\r?$", RegexOptions.Multiline)]
    private static partial Regex FingerprintLine();

    [GeneratedRegex("^  (?<verified>verified: \\{ by: sandro, at: 2099-06-30, fingerprint: \"[0-9a-f]{64}\" \\})\\r?$", RegexOptions.Multiline)]
    private static partial Regex Suggestion();
}
