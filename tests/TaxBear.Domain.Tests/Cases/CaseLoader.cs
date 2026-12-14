using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using TaxBear.Catalog;
using TaxBear.Catalog.Model;
using TaxBear.Catalog.Yaml;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Rules;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Liest die Fallbeispiele eines Steuerjahrs (plan.md, Abschnitt 4, «Fallbeispiele»). Jede Datei ausser
/// <see cref="PendingFile"/> und <see cref="ExceptionsFile"/> ist ein Fall. Geprüft wird das Format, das Profil gegen das
/// Antwortmodell und gegen den Katalog
/// des Jahrs: Abzüge, Steuerhoheiten, Steuerarten und Quellen; erwartete Zeilen passen zu deductions.yaml wie die Zeilen
/// einer Regel. Fehler nennen Datei, Zeile und Spalte.
/// </summary>
internal static partial class CaseLoader
{
    /// <summary>Regeln, deren Fallbeispiele noch fehlen (Entscheidungsprotokoll vom 2026-12-11).</summary>
    public const string PendingFile = "coverage-pending.yaml";

    /// <summary>
    /// Seiten der Abdeckung, die eine Regel bei einer Steuerhoheit nach den Quellen nie erreicht (Entscheidungsprotokoll vom
    /// 2026-12-13, Task 2.7). Die Datei ist freiwillig; fehlt sie, gibt es keine Ausnahmen.
    /// </summary>
    public const string ExceptionsFile = "coverage-exceptions.yaml";

    private static readonly string[] CaseProperties = ["title", "description", "profile", "expected"];
    private static readonly string[] RuleProperties = ["reason", "sources", "lines", "tips"];
    private static readonly string[] TipProperties = ["scope", "tip"];
    private static readonly string[] SourceProperties = ["source", "locator"];
    private static readonly string[] LineProperties = ["jurisdiction", "tax_kind", "scope", "status", "limit", "deductible"];
    private static readonly string[] ExceptionProperties = ["rule", "jurisdiction", "side", "reason", "sources"];

    public static CaseSet Load(string directory, int taxYear, CatalogYearResult catalog)
    {
        var issues = new List<string>();
        var cases = new List<CaseFile>();
        IReadOnlyList<string> pending = [];
        IReadOnlyList<CoverageException> exceptions = [];
        if (!Directory.Exists(directory))
        {
            return new CaseSet(taxYear, cases, pending, exceptions, [$"{Display(directory)}: Der Ordner der Fallbeispiele fehlt."]);
        }

        foreach (var path in Directory.EnumerateFiles(directory).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(path) == PendingFile)
            {
                pending = LoadPending(path, issues);
            }
            else if (Path.GetFileName(path) == ExceptionsFile)
            {
                exceptions = LoadExceptions(path, taxYear, catalog, issues);
            }
            else if (Path.GetExtension(path) != ".yaml")
            {
                issues.Add($"{Display(path)}: Im Ordner der Fallbeispiele stehen nur YAML-Dateien mit der Endung .yaml.");
            }
            else if (LoadCase(path, taxYear, catalog, issues) is { } file)
            {
                cases.Add(file);
            }
        }

        if (!File.Exists(Path.Combine(directory, PendingFile)))
        {
            issues.Add($"{Display(directory)}: {PendingFile} fehlt; ohne offene Regeln steht dort «rules: []».");
        }

        return new CaseSet(taxYear, cases, pending, exceptions, issues);
    }

    private static CaseFile? LoadCase(string path, int taxYear, CatalogYearResult catalog, List<string> issues)
    {
        if (Read(path, issues) is not { } document)
        {
            return null;
        }

        var reporter = new Reporter(path, document, issues);
        if (document.Root is not JsonObject root)
        {
            reporter.Add(string.Empty, "Ein Fallbeispiel ist ein Objekt mit title, profile und expected.");
            return null;
        }

        reporter.OnlyProperties(root, string.Empty, CaseProperties);
        var title = reporter.Text(root, string.Empty, "title");
        if (root["description"] is { } description && description.GetValueKind() != JsonValueKind.String)
        {
            reporter.Add("/description", "Die Beschreibung ist ein Text.");
        }

        var profile = new TaxpayerProfile();
        if (root["profile"] is JsonObject profileNode)
        {
            var result = ProfileJson.Read(JsonDocument.Parse(profileNode.ToJsonString()).RootElement);
            profile = result.Profile;
            foreach (var issue in result.Issues)
            {
                reporter.Add("/profile" + issue.Pointer, issue.Message);
            }
        }
        else
        {
            reporter.Add(root.ContainsKey("profile") ? "/profile" : string.Empty, "Das Pflichtfeld «profile» fehlt oder ist kein Objekt mit den Feldern des Haushalts.");
        }

        var expected = new Dictionary<string, ExpectedRule>(StringComparer.Ordinal);
        if (root["expected"] is JsonObject expectedNode)
        {
            var deductions = (catalog.Deductions?.Deductions ?? []).DistinctBy(deduction => deduction.Id).ToDictionary(deduction => deduction.Id, StringComparer.Ordinal);
            foreach (var (id, node) in expectedNode)
            {
                var pointer = $"/expected/{id}";
                if (!deductions.TryGetValue(id, out var deduction))
                {
                    reporter.Add(pointer, $"Den Abzug «{id}» gibt es in deductions.yaml {taxYear} nicht.");
                }
                else if (ReadRule(node, pointer, profile, taxYear, catalog, deduction, reporter) is { } rule)
                {
                    expected[id] = rule;
                }
            }
        }
        else
        {
            reporter.Add(root.ContainsKey("expected") ? "/expected" : string.Empty, "Das Pflichtfeld «expected» fehlt oder ist kein Objekt; ohne Erwartungen steht dort «expected: {}».");
        }

        return reporter.Count == 0 && title is not null
            ? new CaseFile(Path.GetFileNameWithoutExtension(path), taxYear, title, profile, expected)
            : null;
    }

    private static ExpectedRule? ReadRule(JsonNode? node, string pointer, TaxpayerProfile profile, int taxYear, CatalogYearResult catalog, DeductionEntry deduction, Reporter reporter)
    {
        if (node is not JsonObject rule)
        {
            reporter.Add(pointer, "Eine Erwartung ist ein Objekt mit reason, sources, lines und wahlweise tips.");
            return null;
        }

        var before = reporter.Count;
        reporter.OnlyProperties(rule, pointer, RuleProperties);
        var reason = reporter.Text(rule, pointer, "reason");

        var sources = ReadSources(rule, pointer, taxYear, catalog, reporter, "Jede Erwartung nennt mindestens eine Quelle mit Fundstelle (sources).");
        var lines = new List<ExpectedLine>();
        if (rule["lines"] is JsonArray lineNodes)
        {
            for (var index = 0; index < lineNodes.Count; index++)
            {
                var location = $"{pointer}/lines/{index}";
                if (ReadLine(lineNodes[index], location, profile, catalog, reporter) is { } line)
                {
                    if (lines.Any(other => other.Key == line.Key))
                    {
                        reporter.Add(location, $"Die Zeile {line.Key} kommt mehrfach vor.");
                    }

                    CheckOffer(deduction, line, location, reporter);
                    lines.Add(line);
                }
            }
        }
        else
        {
            reporter.Add(rule.ContainsKey("lines") ? $"{pointer}/lines" : pointer, "Das Pflichtfeld «lines» fehlt; ohne Zeilen steht dort «lines: []» (nicht anwendbar).");
        }

        var tips = new List<ExpectedTip>();
        if (rule["tips"] is JsonArray tipNodes)
        {
            for (var index = 0; index < tipNodes.Count; index++)
            {
                var location = $"{pointer}/tips/{index}";
                if (ReadTip(tipNodes[index], location, profile, deduction, reporter) is { } tip)
                {
                    if (tips.Contains(tip))
                    {
                        reporter.Add(location, $"Der Tipp {tip} kommt mehrfach vor.");
                    }

                    tips.Add(tip);
                }
            }
        }
        else if (rule.ContainsKey("tips"))
        {
            reporter.Add($"{pointer}/tips", "«tips» ist eine Liste von Tipps mit scope und tip; ohne Tipps fehlt das Feld.");
        }

        return reporter.Count == before && reason is not null ? new ExpectedRule(reason, sources, lines, tips) : null;
    }

    /// <summary>Ein erwarteter Tipp: Bezug im Profil und Schlüssel beim Abzug unter tips (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</summary>
    private static ExpectedTip? ReadTip(JsonNode? node, string pointer, TaxpayerProfile profile, DeductionEntry deduction, Reporter reporter)
    {
        if (node is not JsonObject tip)
        {
            reporter.Add(pointer, "Ein Tipp ist ein Objekt mit scope und tip.");
            return null;
        }

        var before = reporter.Count;
        reporter.OnlyProperties(tip, pointer, TipProperties);
        var scope = ReadScope(tip, pointer, profile, reporter);
        var key = reporter.Text(tip, pointer, "tip");
        if (key is not null && deduction.Tips?.ContainsKey(key) != true)
        {
            reporter.Add($"{pointer}/tip", $"Den Tipp «{key}» gibt es beim Abzug «{deduction.Id}» unter tips nicht.");
        }

        return reporter.Count == before && scope is { } s && key is not null ? new ExpectedTip(s, key) : null;
    }

    /// <summary>Ein Bezug, den es im Profil gibt.</summary>
    private static Scope? ReadScope(JsonObject node, string pointer, TaxpayerProfile profile, Reporter reporter)
    {
        if (reporter.Text(node, pointer, "scope") is not { } scopeText)
        {
            return null;
        }

        if (!Scope.TryParse(scopeText, out var parsed))
        {
            reporter.Add($"{pointer}/scope", $"«{scopeText}» ist kein Bezug; erwartet household, person:1, child:1 oder supported_person:1.");
            return null;
        }

        if (AnswerModel.Entity(profile, parsed) is null)
        {
            reporter.Add($"{pointer}/scope", $"Den Bezug {parsed} gibt es im Profil nicht.");
            return null;
        }

        return parsed;
    }

    /// <summary>Quellen aus dem Register des Steuerjahrs mit Fundstelle, mindestens eine.</summary>
    private static List<CaseSource> ReadSources(JsonObject node, string pointer, int taxYear, CatalogYearResult catalog, Reporter reporter, string missing)
    {
        var register = catalog.Sources?.Sources.Select(source => source.Id).ToHashSet(StringComparer.Ordinal) ?? [];
        var sources = new List<CaseSource>();
        if (node["sources"] is not JsonArray { Count: > 0 } sourceNodes)
        {
            reporter.Add(node.ContainsKey("sources") ? $"{pointer}/sources" : pointer, missing);
            return sources;
        }

        for (var index = 0; index < sourceNodes.Count; index++)
        {
            var location = $"{pointer}/sources/{index}";
            if (sourceNodes[index] is not JsonObject source)
            {
                reporter.Add(location, "Eine Quelle ist ein Objekt mit source und locator.");
                continue;
            }

            reporter.OnlyProperties(source, location, SourceProperties);
            var id = reporter.Text(source, location, "source");
            var locator = reporter.Text(source, location, "locator");
            if (id is not null && !register.Contains(id))
            {
                reporter.Add($"{location}/source", $"Die Quelle «{id}» steht nicht im Register {taxYear} (sources.yaml).");
            }

            if (id is not null && locator is not null)
            {
                sources.Add(new CaseSource(id, locator));
            }
        }

        return sources;
    }

    /// <summary>Eine Steuerhoheit aus catalog.yaml des Steuerjahrs.</summary>
    private static JurisdictionId? ReadJurisdiction(JsonObject node, string pointer, CatalogYearResult catalog, Reporter reporter)
    {
        if (reporter.Text(node, pointer, "jurisdiction") is not { } name)
        {
            return null;
        }

        if (catalog.Catalog?.Jurisdictions.ContainsKey(name) == true)
        {
            return new JurisdictionId(name);
        }

        reporter.Add($"{pointer}/jurisdiction", $"Die Steuerhoheit «{name}» fehlt in catalog.yaml.");
        return null;
    }

    /// <summary>
    /// Eine erwartete Zeile passt zu deductions.yaml, wie es der Regelvertrag von den Zeilen einer Regel verlangt: Steuerhoheit
    /// und Steuerart nur, wo es den Abzug gibt, sonst «gibt es nicht»; «automatisch» nur mit automatic: true
    /// (Entscheidungsprotokoll vom 2026-12-12).
    /// </summary>
    private static void CheckOffer(DeductionEntry deduction, ExpectedLine line, string pointer, Reporter reporter)
    {
        var taxKind = TaxKinds.Names.NameOf(line.TaxKind);
        if (!deduction.Jurisdictions.TryGetValue(line.Jurisdiction.Value, out var offered))
        {
            if (line.Status != Applicability.NotOffered)
            {
                reporter.Add($"{pointer}/status", $"Den Abzug «{deduction.Id}» gibt es nach deductions.yaml bei {line.Jurisdiction} nicht; erwartet not_offered oder keine Zeile.");
            }
        }
        else if (!offered.TaxKinds.Contains(taxKind, StringComparer.Ordinal))
        {
            reporter.Add($"{pointer}/tax_kind", $"Den Abzug «{deduction.Id}» gibt es nach deductions.yaml bei {line.Jurisdiction} nur für {string.Join(", ", offered.TaxKinds)}; die Zeile für {taxKind} entfällt.");
        }
        else if (line.Status == Applicability.NotOffered)
        {
            reporter.Add($"{pointer}/status", $"«not_offered» passt nicht: Den Abzug «{deduction.Id}» gibt es nach deductions.yaml bei {line.Jurisdiction} für {taxKind}.");
        }
        else if (line.Status == Applicability.Automatic && !offered.Automatic)
        {
            reporter.Add($"{pointer}/status", $"«automatic» nur, wenn deductions.yaml den Abzug «{deduction.Id}» bei {line.Jurisdiction} mit automatic: true führt.");
        }
    }

    private static ExpectedLine? ReadLine(JsonNode? node, string pointer, TaxpayerProfile profile, CatalogYearResult catalog, Reporter reporter)
    {
        if (node is not JsonObject line)
        {
            reporter.Add(pointer, "Eine Zeile ist ein Objekt mit jurisdiction, tax_kind, scope und status.");
            return null;
        }

        var before = reporter.Count;
        reporter.OnlyProperties(line, pointer, LineProperties);

        var jurisdiction = ReadJurisdiction(line, pointer, catalog, reporter);
        TaxKind? taxKind = null;
        if (reporter.Text(line, pointer, "tax_kind") is { } kindName)
        {
            if (!TaxKinds.Names.TryParse(kindName, out var kind))
            {
                reporter.Add($"{pointer}/tax_kind", $"Die Steuerart «{kindName}» gibt es nicht. Erlaubt: {string.Join(", ", TaxKinds.Names.Names)}.");
            }
            else if (jurisdiction is { } known && !catalog.Catalog!.Jurisdictions[known.Value].TaxKinds.Contains(kindName, StringComparer.Ordinal))
            {
                reporter.Add($"{pointer}/tax_kind", $"Die Steuerart «{kindName}» gibt es bei {known} nicht.");
            }
            else
            {
                taxKind = kind;
            }
        }

        var scope = ReadScope(line, pointer, profile, reporter);

        Applicability? status = null;
        if (reporter.Text(line, pointer, "status") is { } statusName)
        {
            if (Applicabilities.Names.TryParse(statusName, out var parsed))
            {
                status = parsed;
            }
            else
            {
                reporter.Add($"{pointer}/status", $"Den Status «{statusName}» gibt es nicht. Erlaubt: {string.Join(", ", Applicabilities.Names.Names)}.");
            }
        }

        var limit = reporter.Amount(line, pointer, "limit");
        var deductible = reporter.Amount(line, pointer, "deductible");
        return reporter.Count == before && jurisdiction is { } j && taxKind is { } k && scope is { } s && status is { } a
            ? new ExpectedLine(j, k, s, a, limit, deductible)
            : null;
    }

    private static List<string> LoadPending(string path, List<string> issues)
    {
        var rules = new List<string>();
        if (Read(path, issues) is not { } document)
        {
            return rules;
        }

        var reporter = new Reporter(path, document, issues);
        if (document.Root is not JsonObject { Count: 1 } root || root["rules"] is not JsonArray list)
        {
            reporter.Add(string.Empty, "Die Liste hat nur das Feld «rules» mit den IDs der Regeln, z. B. «rules: [fahrkosten]».");
            return rules;
        }

        for (var index = 0; index < list.Count; index++)
        {
            var id = list[index]?.GetValueKind() == JsonValueKind.String ? list[index]!.GetValue<string>() : null;
            if (id is null || !IdPattern().IsMatch(id))
            {
                reporter.Add($"/rules/{index}", "Erwartet die ID eines Abzugs, z. B. fahrkosten.");
            }
            else if (rules.Contains(id, StringComparer.Ordinal))
            {
                reporter.Add($"/rules/{index}", $"«{id}» kommt mehrfach vor.");
            }
            else
            {
                rules.Add(id);
            }
        }

        return rules;
    }

    /// <summary>
    /// Ausnahmen der Abdeckung: je Eintrag Regel, Steuerhoheit, Seite, Grund und Quellen. Ob die Regel registriert ist und
    /// ob ein Fall die Seite doch abdeckt, prüft <see cref="Coverage"/>.
    /// </summary>
    private static List<CoverageException> LoadExceptions(string path, int taxYear, CatalogYearResult catalog, List<string> issues)
    {
        var exceptions = new List<CoverageException>();
        if (Read(path, issues) is not { } document)
        {
            return exceptions;
        }

        var reporter = new Reporter(path, document, issues);
        if (document.Root is not JsonObject { Count: 1 } root || root["exceptions"] is not JsonArray list)
        {
            reporter.Add(string.Empty, "Die Datei hat nur das Feld «exceptions» mit einer Liste von Ausnahmen; ohne Ausnahmen steht dort «exceptions: []».");
            return exceptions;
        }

        for (var index = 0; index < list.Count; index++)
        {
            var pointer = $"/exceptions/{index}";
            if (list[index] is not JsonObject entry)
            {
                reporter.Add(pointer, "Eine Ausnahme ist ein Objekt mit rule, jurisdiction, side, reason und sources.");
                continue;
            }

            var before = reporter.Count;
            reporter.OnlyProperties(entry, pointer, ExceptionProperties);
            var rule = reporter.Text(entry, pointer, "rule");
            if (rule is not null && !IdPattern().IsMatch(rule))
            {
                reporter.Add($"{pointer}/rule", "Erwartet die ID eines Abzugs, z. B. versicherungsabzug.");
            }

            var jurisdiction = ReadJurisdiction(entry, pointer, catalog, reporter);
            CoverageSide? side = null;
            if (reporter.Text(entry, pointer, "side") is { } sideName)
            {
                side = CoverageSides.TryParse(sideName);
                if (side is null)
                {
                    reporter.Add($"{pointer}/side", $"Die Seite «{sideName}» gibt es nicht. Erlaubt: {string.Join(", ", CoverageSides.Names)}.");
                }
            }

            var reason = reporter.Text(entry, pointer, "reason");
            var sources = ReadSources(entry, pointer, taxYear, catalog, reporter, "Jede Ausnahme nennt mindestens eine Quelle mit Fundstelle (sources).");
            if (reporter.Count != before || rule is null || jurisdiction is not { } known || side is not { } knownSide || reason is null)
            {
                continue;
            }

            var exception = new CoverageException(rule, known, knownSide, reason, sources);
            if (exceptions.Any(other => other.Key == exception.Key))
            {
                reporter.Add(pointer, $"Die Ausnahme «{exception.Key}» kommt mehrfach vor.");
            }
            else
            {
                exceptions.Add(exception);
            }
        }

        return exceptions;
    }

    private static YamlJsonDocument? Read(string path, List<string> issues)
    {
        try
        {
            return YamlJsonReader.Read(File.ReadAllText(path));
        }
        catch (YamlFormatException exception)
        {
            issues.Add(string.Create(CultureInfo.InvariantCulture, $"{Display(path)}:{exception.Position.Line}:{exception.Position.Column}: {exception.Message}"));
            return null;
        }
    }

    /// <summary>Pfad relativ zum Repository, sonst absolut.</summary>
    internal static string Display(string path)
    {
        var relative = Path.GetRelativePath(RepositoryLayout.Root, path);
        return (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative) ? path : relative).Replace('\\', '/');
    }

    // Wie id in catalog/schemas/common.schema.json
    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();

    /// <summary>Sammelt Fehler mit Datei, Zeile und Spalte.</summary>
    private sealed class Reporter(string path, YamlJsonDocument document, List<string> issues)
    {
        public int Count { get; private set; }

        public void Add(string pointer, string message)
        {
            var position = document.PositionOf(pointer);
            issues.Add(string.Create(CultureInfo.InvariantCulture, $"{Display(path)}:{position.Line}:{position.Column}: {message}"));
            Count++;
        }

        public void OnlyProperties(JsonObject node, string pointer, string[] allowed)
        {
            foreach (var (name, _) in node)
            {
                if (!allowed.Contains(name, StringComparer.Ordinal))
                {
                    Add($"{pointer}/{name}", $"Das Feld «{name}» ist hier nicht vorgesehen. Erlaubt: {string.Join(", ", allowed)}.");
                }
            }
        }

        /// <summary>Ein Pflichtfeld mit Text, nicht leer.</summary>
        public string? Text(JsonObject node, string pointer, string name)
        {
            if (node[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetValue<string>()))
            {
                return value.GetValue<string>();
            }

            Add(node.ContainsKey(name) ? $"{pointer}/{name}" : pointer, $"Das Pflichtfeld «{name}» fehlt oder ist kein Text.");
            return null;
        }

        /// <summary>Ein Betrag in CHF, nicht negativ; fehlt er, ist er leer.</summary>
        public decimal? Amount(JsonObject node, string pointer, string name)
        {
            if (!node.ContainsKey(name))
            {
                return null;
            }

            if (node[name] is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<decimal>(out var amount) && amount >= 0)
            {
                return amount;
            }

            Add($"{pointer}/{name}", $"«{name}» ist ein Betrag in CHF, nicht negativ; ohne Betrag fällt das Feld weg.");
            return null;
        }
    }
}
