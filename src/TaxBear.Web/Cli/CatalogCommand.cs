using System.Globalization;

using TaxBear.Catalog;
using TaxBear.Catalog.Fingerprints;

namespace TaxBear.Web.Cli;

/// <summary>
/// CLI-Befehle <c>catalog validate</c> und <c>catalog fingerprint</c> (Task 1.5). Exitcode 0 heisst in Ordnung, 1 Fehler im
/// Katalog oder Eintrag nicht bereit, 2 falscher Aufruf. Meldungen auf Deutsch (plan.md, Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal static class CatalogCommand
{
    public const string Name = "catalog";

    private const string DirectoryOption = "--catalog-dir";

    private const string Usage =
        """
        Aufruf:
          catalog validate [--catalog-dir <ordner>]
          catalog fingerprint <jahr> <be|ch|deduction> <id> [--catalog-dir <ordner>]

        validate     prüft alle Steuerjahre: Schema, Referenzen, Quellen mit Prüfsumme, Verifizierungen
        fingerprint  zeigt die geprüften Angaben eines Parameters (be, ch) oder Abzugs (deduction) mit Fingerprint
        Ohne --catalog-dir gilt der Ordner catalog neben der App.
        """;

    /// <param name="today">Heutiges Datum (UTC); für Tests einstellbar.</param>
    public static int Run(string[] args, TextWriter output, DateOnly? today = null)
    {
        var arguments = new List<string>(args);
        var directory = Path.Combine(AppContext.BaseDirectory, "catalog");
        var option = arguments.IndexOf(DirectoryOption);
        if (option >= 0)
        {
            if (option + 1 >= arguments.Count)
            {
                return UsageError(output, $"Nach {DirectoryOption} fehlt der Ordner.");
            }

            directory = Path.GetFullPath(arguments[option + 1]);
            arguments.RemoveRange(option, 2);
        }

        var date = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return arguments switch
        {
            ["validate"] => Validate(directory, date, output),
            ["fingerprint", var year, var kind, var id] => Fingerprint(directory, date, year, kind, id, output),
            _ => UsageError(output, null),
        };
    }

    private static int Validate(string directory, DateOnly today, TextWriter output)
    {
        var result = CatalogValidator.Validate(directory, today);
        output.WriteLine($"Katalog: {directory}");
        foreach (var year in result.Years)
        {
            WriteSummary(year, output);
        }

        if (result.IsValid)
        {
            output.WriteLine("Keine Fehler.");
            return 0;
        }

        output.WriteLine();
        foreach (var issue in result.Issues)
        {
            output.WriteLine(issue);
        }

        output.WriteLine(result.Issues.Count == 1 ? "1 Fehler." : $"{result.Issues.Count} Fehler.");
        return 1;
    }

    private static void WriteSummary(CatalogYearResult year, TextWriter output)
    {
        var status = year.Catalog?.Status switch
        {
            "published" => $"veröffentlicht am {year.Catalog.PublishedOn}",
            "draft" => "Entwurf",
            _ => "Status unbekannt",
        };
        var parameters = year.Entries.Where(entry => entry.Type == EntryFingerprint.ParameterType).ToList();
        var deductions = year.Entries.Where(entry => entry.Type == EntryFingerprint.DeductionType).ToList();
        var perJurisdiction = string.Join(
            ", ",
            year.Parameters.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key} {pair.Value.Parameters.Count}"));

        output.WriteLine(
            $"Steuerjahr {year.TaxYear} ({status}): {year.Sources?.Sources.Count ?? 0} Quellen, Parameter {perJurisdiction}, "
            + $"{deductions.Count} Abzüge, {year.Questions?.Cards.Count ?? 0} Fragekarten, {year.Questions?.Questions.Count ?? 0} Fragen");
        output.WriteLine(
            $"  verifiziert: {Verified(parameters)} von {parameters.Count} Parametern, {Verified(deductions)} von {deductions.Count} Abzügen; "
            + $"öffentlich sichtbar: {year.PublicDeductions} Abzüge");

        static int Verified(List<VerifiableEntry> entries) => entries.Count(entry => entry.State == VerificationState.Verified);
    }

    private static int Fingerprint(string directory, DateOnly today, string yearText, string kind, string id, TextWriter output)
    {
        if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out var taxYear))
        {
            return UsageError(output, $"{yearText} ist kein Steuerjahr.");
        }

        if (kind != EntryFingerprint.DeductionType && !(kind.Length == 2 && kind.All(char.IsAsciiLetterLower)))
        {
            return UsageError(output, $"{kind} ist weder eine Steuerhoheit (be, ch) noch deduction.");
        }

        var result = CatalogValidator.Validate(directory, today);

        // Ein abgelaufener Vermerk ist genau der Fall, für den es den neuen Fingerprint braucht; alles andere zuerst beheben.
        var blocking = result.Issues.Where(issue => issue.Code != CatalogIssueCode.Verification).ToList();
        if (blocking.Count > 0)
        {
            foreach (var issue in blocking)
            {
                output.WriteLine(issue);
            }

            output.WriteLine("Der Katalog hat Fehler. Zuerst die Fehler beheben, dann den Fingerprint holen.");
            return 1;
        }

        var type = kind == EntryFingerprint.DeductionType ? EntryFingerprint.DeductionType : EntryFingerprint.ParameterType;
        var jurisdiction = type == EntryFingerprint.ParameterType ? kind : null;
        var entry = result.Years
            .Where(year => year.TaxYear == taxYear)
            .SelectMany(year => year.Entries)
            .FirstOrDefault(candidate => candidate.Type == type && candidate.Jurisdiction == jurisdiction && candidate.Id == id);
        if (entry?.Fingerprint is not { } fingerprint)
        {
            output.WriteLine(type == EntryFingerprint.ParameterType
                ? $"Den Parameter {kind}:{id} gibt es im Steuerjahr {yearText} nicht."
                : $"Den Abzug {id} gibt es im Steuerjahr {yearText} nicht.");
            return 1;
        }

        var title = type == EntryFingerprint.ParameterType ? $"Parameter {jurisdiction}:{id}" : $"Abzug {id}";
        output.WriteLine($"Steuerjahr {taxYear}, {title} ({entry.File}, Zeile {entry.Line})");
        output.WriteLine("Quellen:");
        foreach (var source in entry.Sources)
        {
            output.WriteLine($"  {source.Id}: {source.Title} ({source.Version})");
            output.WriteLine($"    {source.Url}");
            output.WriteLine($"    SHA-256 {source.Sha256}, abgerufen {source.Retrieved}, Archivdatei {source.ArchiveFile}");
        }

        output.WriteLine("Geprüfte Angaben (Grundlage des Fingerprints):");
        output.WriteLine($"  {fingerprint.Canonical}");
        output.WriteLine($"Fingerprint: {fingerprint.Value}");
        output.WriteLine(entry.State switch
        {
            VerificationState.Verified => $"Verifizierung: gültig ({entry.Verified!.By}, {entry.Verified.At})",
            VerificationState.Invalid => "Verifizierung: ungültig, siehe catalog validate",
            _ => "Verifizierung: keine",
        });

        if (!entry.HasValue)
        {
            output.WriteLine("Der Parameter hat noch keinen Wert. Verifizieren lässt er sich erst mit Wert.");
            return 1;
        }

        output.WriteLine("Nach eigener Prüfung in der Datei eintragen:");
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  verified: {{ by: sandro, at: {today:yyyy-MM-dd}, fingerprint: \"{fingerprint.Value}\" }}"));
        return 0;
    }

    private static int UsageError(TextWriter output, string? problem)
    {
        if (problem is not null)
        {
            output.WriteLine(problem);
        }

        output.WriteLine(Usage);
        return 2;
    }
}
