using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;
using TaxBear.Catalog.Schemas;
using TaxBear.Domain.Rules;

namespace TaxBear.Catalog.Validation;

/// <summary>
/// Prüft ein Steuerjahr. Die Teile stehen in eigenen Dateien: Ordner und <c>catalog.yaml</c> hier, dann Register,
/// Parameter, Abzüge, Fragen und Verifizierungen. Fehlt eine Datei oder entspricht sie nicht dem Schema, entfallen die
/// Prüfungen, die auf ihr aufbauen; die übrigen laufen weiter.
/// </summary>
internal sealed partial class CatalogYearValidator(string catalogDirectory, int taxYear, DateOnly today, IReadOnlyList<IDeductionRule> rules, IssueCollector issues)
{
    private static readonly string[] FixedFiles =
        [CatalogValidator.CatalogFile, CatalogValidator.SourcesFile, CatalogValidator.DeductionsFile, CatalogValidator.QuestionsFile];

    private readonly string folder = taxYear.ToString(CultureInfo.InvariantCulture);
    private readonly Dictionary<string, CatalogFile<ParametersDocument>> parameters = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SourceEntry> register = new(StringComparer.Ordinal);
    private readonly List<VerifiableEntry> entries = [];

    private CatalogFile<CatalogDocument>? catalog;
    private CatalogFile<SourceRegisterDocument>? sources;
    private CatalogFile<DeductionsDocument>? deductions;
    private CatalogFile<QuestionsDocument>? questions;

    /// <summary>Steuerhoheiten aus <c>catalog.yaml</c>; <c>null</c>, wenn die Datei fehlt oder fehlerhaft ist.</summary>
    private IReadOnlyDictionary<string, JurisdictionDefinition>? Jurisdictions => catalog?.Document?.Jurisdictions;

    public CatalogYearResult Run()
    {
        catalog = Read(CatalogValidator.CatalogFile, CatalogSchemas.Catalog, CatalogJsonContext.Default.CatalogDocument);
        CheckCatalog();

        var parameterFiles = CheckFolder();

        sources = Read(CatalogValidator.SourcesFile, CatalogSchemas.Sources, CatalogJsonContext.Default.SourceRegisterDocument);
        CheckSources();

        foreach (var jurisdiction in parameterFiles)
        {
            var file = Read(CatalogValidator.ParametersFile(jurisdiction), CatalogSchemas.Parameters, CatalogJsonContext.Default.ParametersDocument);
            if (file is not null)
            {
                parameters[jurisdiction] = file;
                CheckParameters(jurisdiction, file);
            }
        }

        deductions = Read(CatalogValidator.DeductionsFile, CatalogSchemas.Deductions, CatalogJsonContext.Default.DeductionsDocument);
        CheckDeductions();

        questions = Read(CatalogValidator.QuestionsFile, CatalogSchemas.Questions, CatalogJsonContext.Default.QuestionsDocument);
        CheckQuestions();

        CheckVerifications();

        return new CatalogYearResult
        {
            TaxYear = taxYear,
            Catalog = catalog?.Document,
            Sources = sources?.Document,
            Parameters = parameters
                .Where(pair => pair.Value.Document is not null)
                .ToDictionary(pair => pair.Key, pair => pair.Value.Document!, StringComparer.Ordinal),
            Deductions = deductions?.Document,
            Questions = questions?.Document,
            Entries = entries,
        };
    }

    private CatalogFile<T>? Read<T>(string fileName, string schemaName, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
        where T : class =>
        CatalogFileReader.Read(catalogDirectory, $"{folder}/{fileName}", schemaName, typeInfo, issues);

    private void Report<T>(CatalogFile<T> file, string pointer, string message, CatalogIssueCode code = CatalogIssueCode.Content)
        where T : class =>
        issues.Add(file.Issue(code, pointer, message));

    /// <summary>Datum JJJJ-MM-TT; das Schema prüft nur die Form.</summary>
    private static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Spätestens morgen, damit ein Datum nach Schweizer Zeit nicht an der UTC-Grenze scheitert.</summary>
    private bool IsInFuture(DateOnly date) => date > today.AddDays(1);

    private void CheckCatalog()
    {
        if (catalog?.Document is not { } document)
        {
            return;
        }

        if (document.TaxYear != taxYear)
        {
            Report(catalog, "/tax_year", $"Das Steuerjahr {document.TaxYear} passt nicht zum Ordner {folder}.");
        }

        if (document.Status == "published")
        {
            if (document.PublishedOn is null)
            {
                Report(catalog, string.Empty, "Ein veröffentlichter Katalog braucht ein Veröffentlichungsdatum (published_on).");
            }
            else if (!TryParseDate(document.PublishedOn, out var published))
            {
                Report(catalog, "/published_on", $"{document.PublishedOn} ist kein gültiges Datum.");
            }
            else if (IsInFuture(published))
            {
                Report(catalog, "/published_on", $"Das Veröffentlichungsdatum {document.PublishedOn} liegt in der Zukunft.");
            }
        }
        else if (document.PublishedOn is not null)
        {
            Report(catalog, "/published_on", "Ein Entwurf hat kein Veröffentlichungsdatum; es kommt mit status: published.");
        }
    }

    /// <summary>Prüft die Dateien im Ordner des Steuerjahrs und gibt die Steuerhoheiten zurück, deren Parameter zu lesen sind.</summary>
    private SortedSet<string> CheckFolder()
    {
        var directory = Path.Combine(catalogDirectory, folder);
        var present = new SortedSet<string>(StringComparer.Ordinal);
        var parameterFiles = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var path in Directory.EnumerateFileSystemEntries(directory).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            var relative = $"{folder}/{name}";
            if (Directory.Exists(path))
            {
                issues.Add(CatalogIssueCode.Structure, relative, "Unterordner sind im Ordner eines Steuerjahrs nicht vorgesehen.");
            }
            else if (ParametersFileName().Match(name) is { Success: true } match)
            {
                var jurisdiction = match.Groups["jurisdiction"].Value;
                parameterFiles.Add(jurisdiction);
                if (Jurisdictions is { } known && !known.ContainsKey(jurisdiction))
                {
                    issues.Add(CatalogIssueCode.Structure, relative, $"Die Steuerhoheit «{jurisdiction}» fehlt in {CatalogValidator.CatalogFile}.");
                }
            }
            else if (FixedFiles.Contains(name, StringComparer.Ordinal))
            {
                present.Add(name);
            }
            else
            {
                issues.Add(
                    CatalogIssueCode.Structure,
                    relative,
                    $"Unbekannte Datei; vorgesehen sind {string.Join(", ", FixedFiles)} und parameters.<steuerhoheit>.yaml.");
            }
        }

        foreach (var name in FixedFiles.Where(name => !present.Contains(name)))
        {
            issues.Add(CatalogIssueCode.Structure, $"{folder}/{name}", "Die Datei fehlt.");
        }

        foreach (var jurisdiction in Jurisdictions?.Keys ?? [])
        {
            if (parameterFiles.Add(jurisdiction))
            {
                issues.Add(CatalogIssueCode.Structure, $"{folder}/{CatalogValidator.ParametersFile(jurisdiction)}", "Die Datei fehlt.");
            }
        }

        return parameterFiles;
    }

    [GeneratedRegex("^parameters\\.(?<jurisdiction>[a-z]{2})\\.yaml$")]
    private static partial Regex ParametersFileName();
}
