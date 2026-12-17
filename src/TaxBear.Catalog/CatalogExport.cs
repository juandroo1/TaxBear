using System.Text.Json;

using TaxBear.Catalog.Fingerprints;
using TaxBear.Catalog.Model;
using TaxBear.Domain.Catalog;

namespace TaxBear.Catalog;

/// <summary>
/// Katalog für die API (Task 1.9): die angebotenen Steuerjahre und der Katalog eines Steuerjahrs im Vertrag aus
/// <c>TaxBear.Domain</c>. Öffentlich nur Abzüge, die mit allen ihren Parametern verifiziert sind, und nur verifizierte
/// Parameter (AK-6.2); im Demo-Modus alles, gekennzeichnet (Entscheidungsprotokoll vom 2026-12-11; Spec 002, Task 1.1).
/// </summary>
public static class CatalogExport
{
    /// <summary>Status eines veröffentlichten Katalogs in <c>catalog.yaml</c>.</summary>
    public const string Published = "published";

    /// <summary>
    /// Angebotene Steuerjahre, aufsteigend: veröffentlichte (AK-1.2), im Demo-Modus auch Entwürfe. Ein Steuerjahr ohne
    /// Fragekarten nie, auch nicht im Demo-Modus: Wer es wählte, käme ohne eine Frage zu einer leeren Auswertung (Spec 002,
    /// AK-1.3).
    /// </summary>
    public static IReadOnlyList<CatalogYearResult> OfferedYears(CatalogValidationResult result, bool includeUnverified)
    {
        ArgumentNullException.ThrowIfNull(result);
        return
        [
            .. result.Years
                .Where(year => includeUnverified || year.Catalog?.Status == Published)
                .Where(year => year.Questions is { Cards.Count: > 0 })
                .OrderBy(year => year.TaxYear),
        ];
    }

    /// <summary>Eintrag eines angebotenen Steuerjahrs für <c>GET /api/catalog</c>.</summary>
    public static OfferedTaxYear Offered(TaxYearCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return new OfferedTaxYear(catalog.TaxYear, catalog.Status, catalog.DataAsOf);
    }

    /// <summary>
    /// Katalog eines Steuerjahrs. Nur für einen Katalog ohne Fehler (<see cref="CatalogValidationResult.IsValid"/>); fehlt
    /// eine Datei, bricht der Export ab.
    /// </summary>
    public static TaxYearCatalog Export(CatalogYearResult year, bool includeUnverified)
    {
        ArgumentNullException.ThrowIfNull(year);
        var catalog = year.Catalog ?? throw Incomplete(year, CatalogValidator.CatalogFile);
        var register = year.Sources ?? throw Incomplete(year, CatalogValidator.SourcesFile);
        var deductions = year.Deductions ?? throw Incomplete(year, CatalogValidator.DeductionsFile);
        var questions = year.Questions ?? throw Incomplete(year, CatalogValidator.QuestionsFile);

        var verifiedParameters = year.VerifiedParameters();
        var verifiedDeductions = year.FullyVerifiedDeductions();

        var parameters = new Dictionary<string, IReadOnlyList<CatalogParameter>>(StringComparer.Ordinal);
        foreach (var jurisdiction in catalog.Jurisdictions.Keys)
        {
            var document = year.Parameters.GetValueOrDefault(jurisdiction)
                ?? throw Incomplete(year, CatalogValidator.ParametersFile(jurisdiction));
            parameters[jurisdiction] =
            [
                .. document.Parameters
                    .Select(parameter => Parameter(parameter, verifiedParameters.Contains($"{jurisdiction}:{parameter.Key}")))
                    .Where(parameter => includeUnverified || parameter.Verified),
            ];
        }

        List<CatalogDeduction> exported =
        [
            .. deductions.Deductions
                .Where(deduction => includeUnverified || verifiedDeductions.Contains(deduction.Id))
                .Select(deduction => Deduction(year, deduction, verifiedDeductions.Contains(deduction.Id))),
        ];

        List<CatalogExit> exits = [.. (questions.Exits ?? []).Select(Exit)];
        var referenced = ReferencedSources(parameters.Values.SelectMany(list => list), exported);
        referenced.UnionWith(exits.Select(exit => exit.Source.Source));

        return new TaxYearCatalog(
            year.TaxYear,
            catalog.Status,
            DataAsOf(year, parameters, exported),
            includeUnverified,
            catalog.TaxpayerKind,
            catalog.Jurisdictions.ToDictionary(pair => pair.Key, pair => new CatalogJurisdiction(pair.Value.TaxKinds), StringComparer.Ordinal),
            parameters,
            exported,
            [.. questions.Cards.Select(Card)],
            [.. questions.Questions.Select(Question)],
            exits,
            [
                .. register.Sources
                    .Where(source => referenced.Contains(source.Id))
                    .Select(source => new CatalogSource(source.Id, source.Title, source.Publisher, source.Version, source.Url)),
            ]);
    }

    private static InvalidOperationException Incomplete(CatalogYearResult year, string file) =>
        new($"Der Katalog {year.TaxYear} ist unvollständig ({file}); zuerst catalog validate ausführen.");

    /// <summary>Stand der Daten: jüngstes Verifizierungsdatum der gelieferten Einträge (AK-1.2).</summary>
    private static string? DataAsOf(
        CatalogYearResult year,
        Dictionary<string, IReadOnlyList<CatalogParameter>> parameters,
        List<CatalogDeduction> deductions)
    {
        var delivered = parameters
            .SelectMany(pair => pair.Value.Select(parameter => (EntryFingerprint.ParameterType, (string?)pair.Key, parameter.Key)))
            .Concat(deductions.Select(deduction => (EntryFingerprint.DeductionType, (string?)null, deduction.Id)))
            .ToHashSet();

        return year.Entries
            .Where(entry => entry.State == VerificationState.Verified && delivered.Contains((entry.Type, entry.Jurisdiction, entry.Id)))
            .Select(entry => entry.Verified!.At)
            .Max(StringComparer.Ordinal);
    }

    private static HashSet<string> ReferencedSources(IEnumerable<CatalogParameter> parameters, List<CatalogDeduction> deductions)
    {
        var referenced = new HashSet<string>(StringComparer.Ordinal);
        foreach (var parameter in parameters)
        {
            referenced.Add(parameter.Source);
        }

        foreach (var deduction in deductions)
        {
            Add(deduction.Jurisdictions.Values.SelectMany(part => part.Sources));
            if (deduction.Location is { } location)
            {
                referenced.Add(location.Source);
            }

            if (deduction.Taxme is { } taxme)
            {
                referenced.Add(taxme.Source);
            }

            if (deduction.AssessmentItem is { } item)
            {
                referenced.Add(item.Source);
            }

            AddStatements(deduction.Conditions);
            AddStatements(deduction.Documents);
            Add((deduction.Tips?.Values ?? []).SelectMany(tip => tip.Sources));
            foreach (var checklistItem in deduction.Items ?? [])
            {
                Add(checklistItem.Sources);
                AddStatements(checklistItem.Details);
                AddStatements(checklistItem.Documents);
            }
        }

        return referenced;

        void AddStatements(IReadOnlyList<CatalogStatement>? statements) => Add((statements ?? []).SelectMany(statement => statement.Sources));

        void Add(IEnumerable<CatalogSourceReference> references) => referenced.UnionWith(references.Select(reference => reference.Source));
    }

    // Ohne Wert fehlt `value` in der Antwort, gleich ob die Datei `value: null` enthält oder nicht.
    private static CatalogParameter Parameter(ParameterEntry parameter, bool verified) =>
        new(
            parameter.Key,
            parameter.Kind,
            parameter.Unit,
            parameter.Scope,
            parameter.Value is { ValueKind: not JsonValueKind.Null } value ? value : null,
            parameter.Source,
            parameter.Locator,
            verified);

    private static CatalogDeduction Deduction(CatalogYearResult year, DeductionEntry deduction, bool verified) =>
        new(
            deduction.Id,
            deduction.Type,
            Text(deduction.Title),
            Text(deduction.Summary),
            deduction.Scope,
            deduction.Jurisdictions.ToDictionary(
                pair => pair.Key,
                pair => new CatalogDeductionJurisdiction(pair.Value.TaxKinds, pair.Value.Automatic, pair.Value.Parameters, References(pair.Value.Sources)),
                StringComparer.Ordinal),
            deduction.Location is { } location
                ? new CatalogLocation(TextOrNull(location.Section), TextOrNull(location.FormField), location.GuideYear, location.Source, location.Locator)
                : null,
            deduction.Taxme is { } taxme
                ? new CatalogTaxme(Text(taxme.Path), TextOrNull(taxme.Detail), taxme.TaxmeYear, taxme.Source, taxme.Locator)
                : null,
            deduction.AssessmentItem is { } item ? new CatalogAssessmentItem(item.Value, item.Source, item.Locator) : null,
            Statements(deduction.Conditions),
            Statements(deduction.Documents),
            deduction.Items is { } items ? [.. items.Select(Item)] : null,
            deduction.Messages?.ToDictionary(pair => pair.Key, pair => Text(pair.Value), StringComparer.Ordinal),
            deduction.Calculations?.ToDictionary(pair => pair.Key, pair => Text(pair.Value), StringComparer.Ordinal),
            deduction.Tips?.ToDictionary(pair => pair.Key, pair => new CatalogTip(Text(pair.Value.Text), References(pair.Value.Sources)), StringComparer.Ordinal),
            verified,
            Reasons(DifferenceNote.Reasons(year, deduction)));

    /// <summary>Gründe für den Vermerk «Kanton und Bund unterschiedlich» in fester Reihenfolge, wie die Katalogwerte geschrieben.</summary>
    private static List<string> Reasons(DifferenceReasons reasons)
    {
        List<string> names = [];
        if (reasons.HasFlag(DifferenceReasons.Jurisdictions))
        {
            names.Add("jurisdictions");
        }

        if (reasons.HasFlag(DifferenceReasons.TaxKinds))
        {
            names.Add("tax_kinds");
        }

        if (reasons.HasFlag(DifferenceReasons.ParameterValues))
        {
            names.Add("parameter_values");
        }

        if (reasons.HasFlag(DifferenceReasons.Statements))
        {
            names.Add("statements");
        }

        return names;
    }

    private static CatalogChecklistItem Item(ChecklistItem item) =>
        new(
            item.Id,
            Text(item.Title),
            Text(item.Text),
            item.Jurisdictions,
            item.Comparison,
            References(item.Sources),
            Statements(item.Details),
            Statements(item.Documents));

    private static List<CatalogStatement>? Statements(IReadOnlyList<Statement>? statements) =>
        statements is null
            ? null
            : [.. statements.Select(statement => new CatalogStatement(Text(statement.Text), statement.Jurisdictions, statement.Comparison, References(statement.Sources)))];

    private static List<CatalogSourceReference> References(IReadOnlyList<SourceReference> references) =>
        [.. references.Select(reference => new CatalogSourceReference(reference.Source, reference.Locator))];

    internal static CatalogQuestionCard Card(QuestionCard card) =>
        new(card.Id, Text(card.Title), card.Topics is { } topics ? Text(topics) : null);

    internal static CatalogQuestion Question(QuestionEntry question) =>
        new(
            question.Id,
            question.Card,
            question.Type,
            Text(question.Text),
            TextOrNull(question.Help),
            question.Target,
            question.Repeat,
            question.Options is { } options ? [.. options.Select(option => new CatalogQuestionOption(option.Value, Text(option.Text)))] : null,
            question.Input is { } input ? new CatalogInputBounds(input.Min, input.Max) : null,
            question.AllowUnknown,
            question.ShowIf is { } condition ? ShowIf(condition) : null);

    internal static CatalogExit Exit(ExitEntry exit) =>
        new(exit.Id, exit.Card, ShowIf(exit.Condition), Text(exit.Text), new CatalogSourceReference(exit.Source.Source, exit.Source.Locator));

    internal static CatalogCondition ShowIf(Condition condition) =>
        new(
            condition.EqualsTo is { } equalsTo ? new CatalogFieldValueCondition(equalsTo.Field, equalsTo.Value) : null,
            condition.In is { } values ? new CatalogFieldValuesCondition(values.Field, values.Values) : null,
            condition.GreaterThan is { } greater ? new CatalogComparisonCondition(greater.Field, greater.Param) : null,
            condition.LessThan is { } less ? new CatalogComparisonCondition(less.Field, less.Param) : null,
            condition.Exists is { } exists ? new CatalogFieldCondition(exists.Field) : null,
            condition.Any is { } any ? new CatalogListCondition(any.List, ShowIf(any.Where)) : null,
            condition.Count is { } count
                ? new CatalogCountCondition(count.List, count.Where is { } where ? ShowIf(where) : null, count.AtLeast)
                : null,
            condition.And is { } and ? [.. and.Select(ShowIf)] : null,
            condition.Or is { } or ? [.. or.Select(ShowIf)] : null,
            condition.Not is { } not ? ShowIf(not) : null);

    private static CatalogText Text(LocalizedText text) => new(text.De, text.Fr);

    private static CatalogText? TextOrNull(LocalizedText? text) => text is null ? null : Text(text);
}
