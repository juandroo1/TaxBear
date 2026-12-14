using System.Globalization;
using System.Text.RegularExpressions;

using TaxBear.Catalog.Fingerprints;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Validation;
using TaxBear.Domain.Rules;

namespace TaxBear.Catalog;

/// <summary>Stand der Verifizierung eines Parameters oder Abzugs.</summary>
public enum VerificationState
{
    /// <summary>Kein Vermerk.</summary>
    Unverified,

    /// <summary>Vermerk vorhanden und gültig.</summary>
    Verified,

    /// <summary>Vermerk vorhanden, aber ungültig (Fehler in <see cref="CatalogValidationResult.Issues"/>).</summary>
    Invalid,
}

/// <summary>Ein Parameter oder Abzug, den Sandro verifizieren kann, mit dem Fingerprint seines aktuellen Stands.</summary>
/// <param name="Type"><see cref="EntryFingerprint.ParameterType"/> oder <see cref="EntryFingerprint.DeductionType"/>.</param>
/// <param name="Jurisdiction">Steuerhoheit eines Parameters; bei Abzügen <c>null</c>.</param>
/// <param name="Id">Schlüssel des Parameters bzw. ID des Abzugs.</param>
/// <param name="Fingerprint"><c>null</c>, wenn eine Quelle im Register fehlt.</param>
/// <param name="HasValue">Bei Parametern: Wert erfasst. Bei Abzügen immer <c>true</c>.</param>
/// <param name="Parameters">Bei Abzügen die verwendeten Parameter als <c>steuerhoheit:schlüssel</c>.</param>
public sealed record VerifiableEntry(
    string Type,
    string? Jurisdiction,
    string Id,
    string File,
    int Line,
    Fingerprint? Fingerprint,
    Verification? Verified,
    VerificationState State,
    bool HasValue,
    IReadOnlyList<SourceEntry> Sources,
    IReadOnlyList<string> Parameters);

/// <summary>Ergebnis für ein Steuerjahr. Dokumente sind <c>null</c>, wenn die Datei fehlt oder nicht dem Schema entspricht.</summary>
public sealed class CatalogYearResult
{
    public required int TaxYear { get; init; }

    public CatalogDocument? Catalog { get; init; }

    public SourceRegisterDocument? Sources { get; init; }

    /// <summary>Parameter je Steuerhoheit.</summary>
    public required IReadOnlyDictionary<string, ParametersDocument> Parameters { get; init; }

    public DeductionsDocument? Deductions { get; init; }

    public QuestionsDocument? Questions { get; init; }

    /// <summary>Parameter und Abzüge mit Fingerprint und Stand der Verifizierung.</summary>
    public required IReadOnlyList<VerifiableEntry> Entries { get; init; }

    /// <summary>Anzahl Abzüge, die die öffentliche App zeigen würde (<see cref="FullyVerifiedDeductions"/>).</summary>
    public int PublicDeductions => FullyVerifiedDeductions().Count;

    /// <summary>Verifizierte Parameter als <c>steuerhoheit:schlüssel</c>.</summary>
    public IReadOnlySet<string> VerifiedParameters()
    {
        // Ein doppelter Schlüssel ist ein Fehler; er zählt dann nicht als verifiziert.
        var states = new Dictionary<string, VerificationState>(StringComparer.Ordinal);
        foreach (var entry in Entries.Where(entry => entry.Type == EntryFingerprint.ParameterType))
        {
            var key = $"{entry.Jurisdiction}:{entry.Id}";
            states[key] = states.ContainsKey(key) ? VerificationState.Invalid : entry.State;
        }

        return states.Where(pair => pair.Value == VerificationState.Verified).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>IDs der Abzüge, die die öffentliche App zeigt: Abzug und alle seine Parameter verifiziert (AK-6.2).</summary>
    public IReadOnlySet<string> FullyVerifiedDeductions()
    {
        var parameters = VerifiedParameters();
        return Entries
            .Where(entry =>
                entry.Type == EntryFingerprint.DeductionType
                && entry.State == VerificationState.Verified
                && entry.Parameters.All(parameters.Contains))
            .Select(entry => entry.Id)
            .ToHashSet(StringComparer.Ordinal);
    }
}

/// <summary>Ergebnis von <see cref="CatalogValidator.Validate"/>.</summary>
public sealed record CatalogValidationResult(IReadOnlyList<CatalogYearResult> Years, IReadOnlyList<CatalogIssue> Issues)
{
    public bool IsValid => Issues.Count == 0;
}

/// <summary>
/// Liest und prüft den Katalog (<c>catalog/&lt;jahr&gt;</c>): Schema, Referenzen, Quellen aus dem Register des eigenen
/// Steuerjahrs, Verifizierungen mit gültigem Fingerprint (Task 1.5; plan.md, Abschnitt 3).
/// </summary>
public static partial class CatalogValidator
{
    public const string CatalogFile = "catalog.yaml";
    public const string SourcesFile = "sources.yaml";
    public const string DeductionsFile = "deductions.yaml";
    public const string QuestionsFile = "questions.yaml";

    /// <summary>Ordner der Schemas im Repo. Der Lader nutzt die eingebetteten Schemas und überspringt ihn.</summary>
    public const string SchemasFolder = "schemas";

    public static string ParametersFile(string jurisdiction) => $"parameters.{jurisdiction}.yaml";

    /// <param name="today">Heutiges Datum (UTC); Datumsangaben dürfen höchstens einen Tag später liegen.</param>
    public static CatalogValidationResult Validate(string catalogDirectory, DateOnly today) =>
        Validate(catalogDirectory, today, RuleRegistry.All);

    /// <param name="rules">Die Regeln, deren Eingabefelder die Fragen abdecken müssen; je Steuerjahr nur die mit einem Abzug im Katalog.</param>
    internal static CatalogValidationResult Validate(string catalogDirectory, DateOnly today, IReadOnlyList<IDeductionRule> rules)
    {
        var issues = new IssueCollector();
        var years = new List<CatalogYearResult>();

        if (!Directory.Exists(catalogDirectory))
        {
            issues.Add(CatalogIssueCode.Structure, ".", $"Der Katalogordner {catalogDirectory} fehlt.");
            return new CatalogValidationResult(years, issues.Issues);
        }

        foreach (var path in Directory.EnumerateFileSystemEntries(catalogDirectory).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (Directory.Exists(path) && YearFolder().IsMatch(name))
            {
                var year = int.Parse(name, NumberStyles.None, CultureInfo.InvariantCulture);
                years.Add(new CatalogYearValidator(catalogDirectory, year, today, rules, issues).Run());
            }
            else if (!(Directory.Exists(path) && name == SchemasFolder))
            {
                issues.Add(CatalogIssueCode.Structure, name, "Unbekannter Eintrag im Katalogordner; vorgesehen sind Ordner mit dem Steuerjahr, z. B. 2026.");
            }
        }

        if (years.Count == 0)
        {
            issues.Add(CatalogIssueCode.Structure, ".", "Der Katalog enthält kein Steuerjahr.");
        }

        return new CatalogValidationResult(years, issues.Issues);
    }

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex YearFolder();
}
