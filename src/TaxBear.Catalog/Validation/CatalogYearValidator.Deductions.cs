using System.Text.RegularExpressions;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>Abzüge, Hinweise und Checklisten <c>deductions.yaml</c>.</summary>
internal sealed partial class CatalogYearValidator
{
    private const string ChecklistType = "checklist";

    /// <summary>Die Steuererklärung, deren Ort die Abzüge nennen, ist die bernische (AK-3.2); ihre Wegleitung gilt für «be».</summary>
    private const string TaxReturnJurisdiction = "be";

    private const string GuideKind = "wegleitung";

    /// <summary>Der Ort in TaxMe-Online stammt aus Bildschirmfotos der Anwendung (Entscheidungsprotokoll vom 2026-12-16, Task 7.6).</summary>
    private const string ApplicationKind = "anwendung";

    private void CheckDeductions()
    {
        if (deductions?.Document is not { } document)
        {
            return;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < document.Deductions.Count; index++)
        {
            var deduction = document.Deductions[index];
            var pointer = CatalogFile<DeductionsDocument>.Pointer("deductions", index);

            if (!ids.Add(deduction.Id))
            {
                Report(deductions, $"{pointer}/id", $"Die ID «{deduction.Id}» kommt mehrfach vor.");
            }

            CheckDeductionType(pointer, deduction);
            foreach (var (jurisdiction, part) in deduction.Jurisdictions)
            {
                CheckDeductionJurisdiction($"{pointer}/jurisdictions/{jurisdiction}", jurisdiction, part);
            }

            var all = deduction.Jurisdictions.Keys.ToArray();
            CheckLocation($"{pointer}/location", deduction.Location);
            CheckTaxme($"{pointer}/taxme", deduction.Taxme);
            if (deduction.AssessmentItem is { } item)
            {
                ResolveSource(deductions, $"{pointer}/assessment_item/source", item.Source, all);
            }

            CheckStatements($"{pointer}/conditions", deduction.Conditions, all);
            CheckStatements($"{pointer}/documents", deduction.Documents, all);
            CheckChecklistItems($"{pointer}/items", deduction.Items, all);
            foreach (var (key, tip) in deduction.Tips ?? new Dictionary<string, DeductionTip>())
            {
                // Ein Tipp gilt für alle Steuerhoheiten des Abzugs (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).
                CheckSourceReferences($"{pointer}/tips/{key}/sources", tip.Sources, all);
            }

            CheckTexts(pointer, deduction, all);
        }
    }

    private void CheckDeductionType(string pointer, DeductionEntry deduction)
    {
        if (deduction.Type == ChecklistType && deduction.Items is not { Count: > 0 })
        {
            Report(deductions!, pointer, "Eine Checkliste braucht Posten (items).");
        }
        else if (deduction.Type != ChecklistType && deduction.Items is { Count: > 0 })
        {
            Report(deductions!, $"{pointer}/items", "Posten (items) gibt es nur bei Checklisten (type: checklist).");
        }
    }

    private void CheckDeductionJurisdiction(string pointer, string jurisdiction, DeductionJurisdiction part)
    {
        if (Jurisdictions is { } known)
        {
            if (!known.TryGetValue(jurisdiction, out var definition))
            {
                Report(deductions!, pointer, $"Die Steuerhoheit «{jurisdiction}» fehlt in {CatalogValidator.CatalogFile}.");
            }
            else
            {
                foreach (var taxKind in part.TaxKinds.Where(taxKind => !definition.TaxKinds.Contains(taxKind, StringComparer.Ordinal)))
                {
                    Report(deductions!, $"{pointer}/tax_kinds", $"Die Steuerart «{taxKind}» gibt es laut {CatalogValidator.CatalogFile} bei «{jurisdiction}» nicht.");
                }
            }
        }

        var keys = parameters.TryGetValue(jurisdiction, out var file) && file.Document is { } document
            ? document.Parameters.Select(parameter => parameter.Key).ToHashSet(StringComparer.Ordinal)
            : null;
        for (var index = 0; index < (part.Parameters?.Count ?? 0); index++)
        {
            var key = part.Parameters![index];
            if (keys is not null && !keys.Contains(key))
            {
                Report(
                    deductions!,
                    $"{pointer}/parameters/{index}",
                    $"Den Parameter «{key}» gibt es in {CatalogValidator.ParametersFile(jurisdiction)} nicht.");
            }
        }

        CheckSourceReferences($"{pointer}/sources", part.Sources, [jurisdiction]);
    }

    private void CheckLocation(string pointer, DeductionLocation? location)
    {
        if (location is null)
        {
            return;
        }

        if (location.Section is null && location.FormField is null)
        {
            Report(deductions!, pointer, "Der Ort braucht einen Abschnitt (section), eine Ziffer im Formular (form_field) oder beides.");
        }

        if (location.GuideYear != taxYear && location.GuideYear != taxYear - 1)
        {
            Report(deductions!, $"{pointer}/guide_year", $"Die Wegleitung ist die des Steuerjahrs {taxYear} oder, solange sie fehlt, des Vorjahrs (AK-3.2).");
        }

        if (ResolveSource(deductions!, $"{pointer}/source", location.Source, [TaxReturnJurisdiction]) is { } source
            && source.Kind != GuideKind)
        {
            Report(deductions!, $"{pointer}/source", $"Der Ort in der Steuererklärung stammt aus einer Wegleitung; «{source.Id}» ist ein Dokument der Art {source.Kind}.");
        }
    }

    /// <summary>
    /// Ort in TaxMe-Online: TaxMe-Online des Steuerjahrs oder, solange es fehlt, des Vorjahrs (AK-3.2); TaxMe-Online gehört
    /// zur bernischen Steuererklärung, die Quelle gilt also für «be».
    /// </summary>
    private void CheckTaxme(string pointer, DeductionTaxme? taxme)
    {
        if (taxme is null)
        {
            return;
        }

        if (taxme.TaxmeYear != taxYear && taxme.TaxmeYear != taxYear - 1)
        {
            Report(deductions!, $"{pointer}/taxme_year", $"TaxMe-Online ist das des Steuerjahrs {taxYear} oder, solange es fehlt, des Vorjahrs (AK-3.2).");
        }

        if (ResolveSource(deductions!, $"{pointer}/source", taxme.Source, [TaxReturnJurisdiction]) is { } source
            && source.Kind != ApplicationKind)
        {
            Report(deductions!, $"{pointer}/source", $"Der Ort in TaxMe-Online stammt aus Bildschirmfotos der Anwendung (Art {ApplicationKind}); «{source.Id}» ist ein Dokument der Art {source.Kind}.");
        }
    }

    private void CheckStatements(string pointer, IReadOnlyList<Statement>? statements, IReadOnlyCollection<string> parentJurisdictions)
    {
        var compared = new List<ComparedStatement>(statements?.Count ?? 0);
        for (var index = 0; index < (statements?.Count ?? 0); index++)
        {
            var statement = statements![index];
            var applicable = CheckStatementJurisdictions($"{pointer}/{index}", statement.Jurisdictions, parentJurisdictions);
            CheckSourceReferences($"{pointer}/{index}/sources", statement.Sources, applicable);
            compared.Add(CheckComparison(
                $"{pointer}/{index}", statement.Text, statement.Jurisdictions, statement.Comparison, statement.Sources, applicable, parentJurisdictions));
        }

        CheckComparedStatements(pointer, compared, parentJurisdictions);
    }

    private void CheckChecklistItems(string pointer, IReadOnlyList<ChecklistItem>? items, IReadOnlyCollection<string> deductionJurisdictions)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var compared = new List<ComparedStatement>(items?.Count ?? 0);
        for (var index = 0; index < (items?.Count ?? 0); index++)
        {
            var item = items![index];
            if (!ids.Add(item.Id))
            {
                Report(deductions!, $"{pointer}/{index}/id", $"Die ID «{item.Id}» kommt in dieser Checkliste mehrfach vor.");
            }

            var applicable = CheckStatementJurisdictions($"{pointer}/{index}", item.Jurisdictions, deductionJurisdictions);
            CheckSourceReferences($"{pointer}/{index}/sources", item.Sources, applicable);
            compared.Add(CheckComparison(
                $"{pointer}/{index}", item.Text, item.Jurisdictions, item.Comparison, item.Sources, applicable, deductionJurisdictions));
            CheckStatements($"{pointer}/{index}/details", item.Details, applicable);
            CheckStatements($"{pointer}/{index}/documents", item.Documents, applicable);
        }

        CheckComparedStatements(pointer, compared, deductionJurisdictions);
    }

    /// <summary>
    /// Eigene Steuerhoheiten einer Angabe müssen zum Abzug gehören; ohne eigene gelten die des Abzugs. Zurück kommen nur die
    /// gültigen, damit eine fremde Steuerhoheit bei den Quellen keine Folgefehler auslöst.
    /// </summary>
    private IReadOnlyCollection<string> CheckStatementJurisdictions(
        string pointer, IReadOnlyList<string>? own, IReadOnlyCollection<string> deductionJurisdictions)
    {
        if (own is null)
        {
            return deductionJurisdictions;
        }

        foreach (var jurisdiction in own.Where(jurisdiction => !deductionJurisdictions.Contains(jurisdiction, StringComparer.Ordinal)))
        {
            Report(deductions!, $"{pointer}/jurisdictions", $"Der Abzug gilt nicht für «{jurisdiction}».");
        }

        return [.. own.Where(jurisdiction => deductionJurisdictions.Contains(jurisdiction, StringComparer.Ordinal))];
    }

    /// <summary>
    /// Jede Quelle gilt laut Register für mindestens eine Steuerhoheit der Angabe, und jede Steuerhoheit der Angabe hat mindestens
    /// eine Quelle, die das Register für sie führt (Entscheidungsprotokoll vom 2026-12-11, Task 1.8b).
    /// </summary>
    private void CheckSourceReferences(string pointer, IReadOnlyList<SourceReference> references, IReadOnlyCollection<string> jurisdictions)
    {
        var resolved = new List<SourceEntry>(references.Count);
        for (var index = 0; index < references.Count; index++)
        {
            if (ResolveSource(deductions!, $"{pointer}/{index}/source", references[index].Source, jurisdictions) is { } source)
            {
                resolved.Add(source);
            }
        }

        // Unbekannte Quellen und Quellen, die für keine Steuerhoheit der Angabe gelten, meldet schon ResolveSource.
        if (resolved.Count < references.Count
            || resolved.Exists(source => !source.Jurisdictions.Intersect(jurisdictions, StringComparer.Ordinal).Any()))
        {
            return;
        }

        foreach (var jurisdiction in jurisdictions.Where(jurisdiction =>
            !resolved.Exists(source => source.Jurisdictions.Contains(jurisdiction, StringComparer.Ordinal))))
        {
            Report(deductions!, pointer, $"Für «{jurisdiction}» nennt die Angabe keine Quelle, die laut Register für diese Steuerhoheit gilt.");
        }
    }

    /// <summary>
    /// Werte aus Parametern stehen in Texten nur als Platzhalter wie <c>{be:schluessel}</c>, nie als Zahl (AK-6.1;
    /// Entscheidungsprotokoll vom 2026-12-11). Der Platzhalter nennt eine Steuerhoheit der Angabe, und der Parameter
    /// steht beim Abzug für diese Steuerhoheit unter <c>parameters</c>.
    /// </summary>
    private void CheckTexts(string pointer, DeductionEntry deduction, IReadOnlyCollection<string> all)
    {
        CheckText($"{pointer}/title", deduction.Title, deduction, all);
        CheckText($"{pointer}/summary", deduction.Summary, deduction, all);
        CheckText($"{pointer}/location/section", deduction.Location?.Section, deduction, all);
        CheckText($"{pointer}/location/form_field", deduction.Location?.FormField, deduction, all);
        CheckText($"{pointer}/taxme/path", deduction.Taxme?.Path, deduction, all);
        CheckText($"{pointer}/taxme/detail", deduction.Taxme?.Detail, deduction, all);
        CheckStatementTexts($"{pointer}/conditions", deduction.Conditions, deduction, all);
        CheckStatementTexts($"{pointer}/documents", deduction.Documents, deduction, all);
        for (var index = 0; index < (deduction.Items?.Count ?? 0); index++)
        {
            var item = deduction.Items![index];
            IReadOnlyCollection<string> applicable = item.Jurisdictions ?? all;
            CheckText($"{pointer}/items/{index}/title", item.Title, deduction, applicable);
            CheckText($"{pointer}/items/{index}/text", item.Text, deduction, applicable);
            CheckStatementTexts($"{pointer}/items/{index}/details", item.Details, deduction, applicable);
            CheckStatementTexts($"{pointer}/items/{index}/documents", item.Documents, deduction, applicable);
        }

        foreach (var (key, message) in deduction.Messages ?? new Dictionary<string, LocalizedText>())
        {
            CheckText($"{pointer}/messages/{key}", message, deduction, all);
        }

        foreach (var (key, tip) in deduction.Tips ?? new Dictionary<string, DeductionTip>())
        {
            CheckText($"{pointer}/tips/{key}/text", tip.Text, deduction, all);
        }

        foreach (var (key, calculation) in deduction.Calculations ?? new Dictionary<string, LocalizedText>())
        {
            CheckCalculation($"{pointer}/calculations/{key}", calculation);
        }
    }

    private void CheckStatementTexts(
        string pointer, IReadOnlyList<Statement>? statements, DeductionEntry deduction, IReadOnlyCollection<string> applicable)
    {
        for (var index = 0; index < (statements?.Count ?? 0); index++)
        {
            var statement = statements![index];
            CheckText($"{pointer}/{index}/text", statement.Text, deduction, statement.Jurisdictions ?? applicable);
        }
    }

    private void CheckText(string pointer, LocalizedText? text, DeductionEntry deduction, IReadOnlyCollection<string> applicable)
    {
        if (text is null)
        {
            return;
        }

        CheckPlaceholders($"{pointer}/de", text.De, deduction, applicable);
        if (text.Fr is { } french)
        {
            CheckPlaceholders($"{pointer}/fr", french, deduction, applicable);
        }
    }

    private void CheckPlaceholders(string pointer, string text, DeductionEntry deduction, IReadOnlyCollection<string> applicable)
    {
        foreach (Match match in Placeholder().Matches(text))
        {
            var jurisdiction = match.Groups["jurisdiction"].Value;
            var key = match.Groups["key"].Value;
            var label = $"Platzhalter «{match.Value}»";
            if (!ParameterKey().IsMatch(key))
            {
                Report(deductions!, pointer, $"{label}: «{key}» ist kein Parameterschlüssel.");
            }
            else if (!deduction.Jurisdictions.TryGetValue(jurisdiction, out var part))
            {
                Report(deductions!, pointer, $"{label}: Der Abzug gilt nicht für «{jurisdiction}».");
            }
            else if (!applicable.Contains(jurisdiction, StringComparer.Ordinal))
            {
                Report(deductions!, pointer, $"{label}: Diese Angabe gilt nur für {string.Join(", ", applicable)}.");
            }
            else if (part.Parameters?.Contains(key, StringComparer.Ordinal) != true)
            {
                Report(deductions!, pointer, $"{label}: Der Parameter fehlt beim Abzug unter jurisdictions/{jurisdiction}/parameters.");
            }
        }

        if (Placeholder().Replace(text, string.Empty).IndexOfAny(['{', '}']) >= 0)
        {
            Report(deductions!, pointer, "Geschweifte Klammern stehen nur in Platzhaltern wie {be:schluessel}.");
        }
    }

    /// <summary>
    /// Texte für den Berechnungsweg nennen die Werte der Regel nur über Platzhalter wie <c>{betrag}</c>, nie Parameter
    /// (Entscheidungsprotokoll vom 2026-12-12, Task 2.3). Die französische Fassung nutzt dieselben Platzhalter.
    /// </summary>
    private void CheckCalculation(string pointer, LocalizedText text)
    {
        var german = CalculationPlaceholders($"{pointer}/de", text.De);
        if (text.Fr is { } french && !CalculationPlaceholders($"{pointer}/fr", french).SetEquals(german))
        {
            Report(deductions!, $"{pointer}/fr", "Die französische Fassung nutzt andere Platzhalter als die deutsche.");
        }
    }

    private HashSet<string> CalculationPlaceholders(string pointer, string text)
    {
        if (Placeholder().IsMatch(text))
        {
            Report(deductions!, pointer, "Texte für den Berechnungsweg nennen keine Parameter, nur Werte der Regel wie {betrag}.");
        }

        if (CalculationPlaceholder().Replace(Placeholder().Replace(text, string.Empty), string.Empty).IndexOfAny(['{', '}']) >= 0)
        {
            Report(deductions!, pointer, "Geschweifte Klammern stehen nur in Platzhaltern wie {betrag}.");
        }

        return [.. CalculationPlaceholder().Matches(text).Select(match => match.Groups["name"].Value)];
    }

    [GeneratedRegex("\\{(?<jurisdiction>[a-z]{2}):(?<key>[^{}\\s]+)\\}")]
    private static partial Regex Placeholder();

    /// <summary>Platzhalter für einen Wert der Regel im Berechnungsweg, z. B. <c>{betrag}</c>.</summary>
    [GeneratedRegex("\\{(?<name>[a-z0-9]+(_[a-z0-9]+)*)\\}")]
    private static partial Regex CalculationPlaceholder();

    /// <summary>Wie <c>parameter_key</c> in <c>common.schema.json</c>.</summary>
    [GeneratedRegex("^[a-z0-9]+(_[a-z0-9]+)*(\\.[a-z0-9]+(_[a-z0-9]+)*)+$")]
    private static partial Regex ParameterKey();
}
