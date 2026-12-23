using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Properties;

/// <summary>
/// Eigenschaften aller Regeln aus <see cref="RuleRegistry"/> (Task 2.11, Entscheidungsprotokoll vom 2026-12-13): An
/// zufälligen Profilen wirft keine Regel, jede hält den Regelvertrag ein (unter anderem übersteigt kein abziehbarer
/// Betrag seinen Höchstbetrag, und keine Zeile ist ohne Quelle) und liest nur ihre Eingabefelder. Dazu hat jede Regel
/// einen Eintrag im Katalog, mit Quellen bei jeder Steuerhoheit und bei jedem ihrer Parameter.
/// </summary>
public sealed class RulePropertyTests
{
    /// <summary>Profile je Steuerjahr. Die Startwerte sind fest, damit jeder Lauf dieselben Profile prüft.</summary>
    public const int ProfilesPerYear = 1000;

    private const int MaxReported = 10;

    public static TheoryData<int> Years => RepositoryCases.Years;

    /// <summary>Startwert eines Profils, z. B. 20260017 für das Profil 17 des Steuerjahrs 2026.</summary>
    public static int Seed(int taxYear, int index) => (taxYear * 10_000) + index;

    [Theory]
    [MemberData(nameof(Years))]
    public void Rules_keep_the_contract_for_random_profiles(int taxYear)
    {
        var catalog = RepositoryCases.Export(taxYear);
        var parameters = TaxYearParameters.From(catalog);
        var failures = new List<string>();
        for (var index = 0; index < ProfilesPerYear && failures.Count < MaxReported; index++)
        {
            var seed = Seed(taxYear, index);
            var profile = RandomProfiles.Create(seed, taxYear, parameters);
            var problems = RuleRegistry.All.SelectMany(rule => Check(rule, $"Startwert {seed}", profile, parameters, catalog)).ToList();
            if (problems.Count > 0)
            {
                failures.Add(
                    $"Startwert {seed}:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", problems)}{Environment.NewLine}"
                    + $"  Profil:{Environment.NewLine}{RandomProfiles.Describe(profile, taxYear)}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Ein eingetragener Betrag bleibt nie ohne Erklärung (Task 6.4d; Entscheidungsprotokoll vom 2026-12-22): Ist ein Abzug
    /// erfüllt und zeigt keinen abziehbaren Betrag, obwohl die Person einen eigenen Betrag des Abzugs angegeben hat, nennt
    /// die Zeile ihn mit den fehlenden Angaben. Ergänzt man alle, verschwindet der Hinweis. Angaben zum Einkommen und
    /// Vermögen, die mehrere Abzüge brauchen, sind keine eigenen Beträge.
    /// </summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void An_entered_amount_without_a_result_is_explained(int taxYear)
    {
        var parameters = TaxYearParameters.From(RepositoryCases.Export(taxYear));
        var failures = new List<string>();
        var completed = 0;
        for (var index = 0; index < ProfilesPerYear && failures.Count < MaxReported; index++)
        {
            var seed = Seed(taxYear, index);
            var profile = RandomProfiles.Create(seed, taxYear, parameters);
            foreach (var (rule, line) in RuleRegistry.All.SelectMany(rule => rule.Evaluate(profile, parameters).Lines.Select(line => (rule, line))))
            {
                var own = OwnAmounts(rule, line, profile, taxYear);
                var silent = line.Status == Applicability.Likely && line.Deductible is null;

                // Ein blosser Hinweis, z. B. auf eine abweichende Quelle, behält die Erklärung, solange eine Angabe fehlt (Task 2.12).
                var advised = line.Status == Applicability.NeedsCheck && line.Deductible is null && line.Pending is { Missing.Count: > 0 };
                if (line.Pending is null ? silent && own.Count > 0 : !silent && !advised)
                {
                    failures.Add($"Startwert {seed}, {rule.Id} {line.Jurisdiction} {line.Scope}: Hinweis {(line.Pending is null ? "fehlt" : "zu viel")}, eingetragen {string.Join(", ", own)}.");
                }

                foreach (var missing in line.Pending?.Missing ?? [])
                {
                    var state = ProfileEdits.Get(profile, missing.Scope, AnswerModel.Find(missing.Field)!, taxYear).State;
                    if (!PendingAmount.Fields.Contains(missing.Field) || (state == AnswerState.Answered && missing.Field != "person.workdays"))
                    {
                        failures.Add($"Startwert {seed}, {rule.Id}: {missing.Field} ist unbekannt oder beantwortet.");
                    }
                }

                if (line.Pending is { Missing.Count: > 0 } pending)
                {
                    var filled = pending.Missing.Aggregate(profile, (current, missing) => Fill(current, missing));
                    var after = rule.Evaluate(filled, parameters).Lines.SingleOrDefault(other => (other.Jurisdiction, other.TaxKind, other.Scope) == (line.Jurisdiction, line.TaxKind, line.Scope));
                    completed++;
                    if (after?.Pending is not null)
                    {
                        failures.Add($"Startwert {seed}, {rule.Id} {line.Jurisdiction} {line.Scope}: Mit {string.Join(", ", pending.Missing)} rechnet die Regel noch nicht.");
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        Assert.True(taxYear != 2026 || completed > 100, $"Nur {completed} Zeilen mit fehlenden Angaben.");
    }

    /// <summary>
    /// Keine Regel ohne Quelle: Den Abzug jeder Regel gibt es im Katalog mindestens eines Steuerjahrs. Wo es ihn gibt,
    /// nennt er bei jeder Steuerhoheit Quellen aus dem Register mit Fundstelle, und jeder Parameter der Regel steht mit
    /// Quelle aus dem Register und Fundstelle im Katalog.
    /// </summary>
    [Fact]
    public void Every_rule_has_sources()
    {
        var catalogs = RepositoryCases.Validation.Years.Select(year => RepositoryCases.Export(year.TaxYear)).ToList();
        var failures = new List<string>();
        foreach (var rule in RuleRegistry.All)
        {
            var entries = catalogs
                .Select(catalog => (Catalog: catalog, Deduction: catalog.Deductions.SingleOrDefault(deduction => deduction.Id == rule.Id)))
                .Where(entry => entry.Deduction is not null)
                .ToList();
            if (entries.Count == 0)
            {
                failures.Add($"{rule.Id}: Den Abzug gibt es in keinem Katalog.");
            }

            foreach (var (catalog, deduction) in entries)
            {
                failures.AddRange(deduction!.Jurisdictions
                    .Where(jurisdiction => !RuleContract.HasSources(jurisdiction.Value.Sources, catalog))
                    .Select(jurisdiction => $"{catalog.TaxYear} {rule.Id}: Bei {jurisdiction.Key} fehlt eine Quelle aus dem Register mit Fundstelle."));
                IReadOnlyCollection<ParameterRef> offered = [.. deduction.Jurisdictions.SelectMany(pair => (pair.Value.Parameters ?? []).Select(key => new ParameterRef(new JurisdictionId(pair.Key), key)))];
                failures.AddRange(rule.ParametersIn(offered)
                    .Where(reference => !RuleContract.HasSource(reference, catalog))
                    .Select(reference => $"{catalog.TaxYear} {rule.Id}: {reference} hat keine Quelle aus dem Register mit Fundstelle."));
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Die Profile des Steuerjahrs 2026 erreichen jede Regel: Bei jeder Steuerhoheit, wo es den Abzug gibt, ist er
    /// mindestens einmal erfüllt. Sonst prüfen die Eigenschaften die Beträge dieser Regel nie.
    /// </summary>
    [Fact]
    public void Profiles_reach_every_rule()
    {
        var catalog = RepositoryCases.Export(2026);
        var parameters = TaxYearParameters.From(catalog);
        var met = new HashSet<(string Rule, JurisdictionId Jurisdiction)>();
        for (var index = 0; index < ProfilesPerYear; index++)
        {
            var profile = RandomProfiles.Create(Seed(2026, index), 2026, parameters);
            foreach (var rule in RuleRegistry.All)
            {
                met.UnionWith(rule.Evaluate(profile, parameters).Lines
                    .Where(line => line.Status is Applicability.Likely or Applicability.Automatic)
                    .Select(line => (rule.Id, line.Jurisdiction)));
            }
        }

        var missing = RuleRegistry.All
            .SelectMany(rule => parameters.Offer(rule.Id)!.Jurisdictions.Keys.Select(jurisdiction => (rule.Id, jurisdiction)))
            .Where(entry => !met.Contains(entry))
            .Select(entry => $"{entry.Id} {entry.jurisdiction}")
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Same_seed_gives_the_same_profile()
    {
        var parameters = TaxYearParameters.From(RepositoryCases.Export(2026));

        Assert.Equal(Describe(Seed(2026, 7), parameters), Describe(Seed(2026, 7), parameters));
        Assert.NotEqual(Describe(Seed(2026, 7), parameters), Describe(Seed(2026, 8), parameters));
    }

    /// <summary>Eine Person, bei Ehepaaren zwei (household.persons).</summary>
    [Fact]
    public void Couples_have_two_persons_and_everyone_else_one()
    {
        var parameters = TaxYearParameters.From(RepositoryCases.Export(2026));
        var profiles = Enumerable.Range(0, 200).Select(index => RandomProfiles.Create(Seed(2026, index), 2026, parameters)).ToList();

        Assert.All(profiles, profile => Assert.Equal(profile.MaritalStatus == Answer.Of(MaritalStatus.Married) ? 2 : 1, profile.Persons.Count));
        Assert.Contains(profiles, profile => profile.Persons.Count == 2);
    }

    /// <summary>
    /// Die Profile eines Steuerjahrs zusammen enthalten bei jedem Feld eine Antwort, «weiss nicht» und «nicht gefragt»,
    /// und jede Liste mit Einträgen; sonst prüfen die Eigenschaften Teile der Regeln nie.
    /// </summary>
    [Fact]
    public void Profiles_reach_every_field()
    {
        var parameters = TaxYearParameters.From(RepositoryCases.Export(2026));
        var seen = new HashSet<(string Path, AnswerState State)>();
        var lists = new HashSet<ScopeKind>();
        for (var index = 0; index < ProfilesPerYear; index++)
        {
            var profile = RandomProfiles.Create(Seed(2026, index), 2026, parameters);
            Collect(seen, profile, ScopeKind.Household);
            foreach (var kind in new[] { ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson })
            {
                foreach (var item in AnswerModel.Items(profile, kind))
                {
                    lists.Add(kind);
                    Collect(seen, item, kind);
                }
            }
        }

        var missing = AnswerModel.Fields
            .Where(field => !field.IsDerived && field.Kind != FieldKind.List)
            .SelectMany(field => new[] { AnswerState.Answered, AnswerState.Unknown, AnswerState.NotAsked }
                .Where(state => !seen.Contains((field.Path, state)))
                .Select(state => $"{field.Path}: {state}"))
            .ToList();

        Assert.Empty(missing);
        Assert.Equal([ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson], lists.Order());
    }

    private static void Collect(HashSet<(string Path, AnswerState State)> seen, object entity, ScopeKind kind)
    {
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived && field.Kind != FieldKind.List))
        {
            seen.Add((field.Path, field.Read(entity, 2026).State));
        }
    }

    private static string Describe(int seed, TaxYearParameters parameters) =>
        RandomProfiles.Describe(RandomProfiles.Create(seed, 2026, parameters), 2026);

    private static IEnumerable<string> Check(IDeductionRule rule, string name, TaxpayerProfile profile, TaxYearParameters parameters, TaxYearCatalog catalog)
    {
        RuleEvaluation evaluation;
        try
        {
            evaluation = rule.Evaluate(profile, parameters);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or ArithmeticException or IndexOutOfRangeException or NullReferenceException or KeyNotFoundException)
        {
            return [$"{rule.Id}: {exception.GetType().Name}: {exception.Message}"];
        }

        return [
            .. RuleContract.Check(rule, evaluation, profile, parameters, catalog).Select(problem => $"{rule.Id}: {problem}"),
            .. InputFieldCheck.Check(rule, [(name, profile)], parameters),
        ];
    }

    /// <summary>Angaben, die mehrere Abzüge brauchen oder nur über die Berechtigung entscheiden.</summary>
    private static readonly HashSet<string> SharedAmounts = new(StringComparer.Ordinal)
    {
        "household.net_income_be", "household.net_income_ch", "household.investment_income_be", "household.investment_income_ch",
        "household.taxable_income_be", "household.taxable_wealth_be", "household.nanny_net_wage",
        "person.net_wage", "person.side_net_wage", "person.replacement_income_amount", "person.self_employment_income", "person.meal_price",
        "child.income", "child.wealth", "supported_person.income", "supported_person.wealth", "supported_person.support",
    };

    /// <summary>Beträge eines anderen Abzugs, die auch andere Regeln lesen: Sie gehören nur zu dieser Regel.</summary>
    private static readonly Dictionary<string, string> Owners = new(StringComparer.Ordinal)
    {
        ["child.maintenance_amount"] = "kinderalimente",
        ["person.pillar_3a_amount"] = "saeule-3a",
    };

    private static List<string> OwnAmounts(IDeductionRule rule, ResultLine line, TaxpayerProfile profile, int taxYear) =>
        line.Pending is not null || line.Status != Applicability.Likely || line.Deductible is not null
            ? []
            : [.. rule.InputFields
                .Where(path => !SharedAmounts.Contains(path) && (!Owners.TryGetValue(path, out var owner) || owner == rule.Id) && path.StartsWith(line.Scope.Kind switch { ScopeKind.Person => "person.", ScopeKind.Child => "child.", _ => "household." }, StringComparison.Ordinal))
                .Select(AnswerModel.Find)
                .OfType<FieldDefinition>()
                .Where(field => field.Kind == FieldKind.Amount && !field.IsDerived && ProfileEdits.Get(profile, line.Scope, field, taxYear).State == AnswerState.Answered)
                .Select(field => field.Path)];

    private static TaxpayerProfile Fill(TaxpayerProfile profile, OpenAnswer missing)
    {
        var field = AnswerModel.Find(missing.Field)!;
        if (missing.Field == "person.workdays")
        {
            profile = ProfileEdits.Set(profile, missing.Scope, AnswerModel.Find("person.home_office_days")!, FieldValue.Number(0));
        }

        return ProfileEdits.Set(
            profile,
            missing.Scope,
            field,
            field.Kind == FieldKind.YesNo ? FieldValue.YesNo(false) : FieldValue.Number(field.Kind == FieldKind.Amount ? 40000 : 5));
    }
}
