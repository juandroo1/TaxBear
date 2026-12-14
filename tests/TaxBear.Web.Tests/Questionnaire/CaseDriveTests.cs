using System.Text.Json;

using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Questionnaire;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Die Fallbeispiele 2026 über die Bedienelemente (Task 3.2): Jede Person aus den Fällen kommt durch den Fragebogen, und
/// die Antworten im Client ergeben dieselbe Auswertung wie der Fall. Der Referenzfall und die Personas brauchen ohne
/// Beträge wenige Karten (AK-2.4), gezählt wie im Browser des Entwicklungsmodus mit der Karte zum Steuerjahr.
/// </summary>
public sealed class CaseDriveTests : QuestionnaireTestContext
{
    private const int TaxYear = RepositoryCatalogs.TaxYear;
    private const int ReferenceCaseLimit = 12;
    private const int PersonaLimit = 25;

    private static readonly JsonSerializerOptions Describe = new() { WriteIndented = false };

    public static TheoryData<string> Cases => RepositoryCatalogs.CaseNames(TaxYear);

    [Theory]
    [MemberData(nameof(Cases))]
    public void Case_is_answered_through_the_controls_with_the_same_results(string name)
    {
        var catalog = RepositoryCatalogs.Of(TaxYear);
        Server.Serve(includesUnverified: true, catalog);
        Stored(null);
        var page = Open();
        var profile = RepositoryCatalogs.CaseProfile(TaxYear, name);
        var driver = new QuestionnaireDriver(page, State, catalog);

        driver.Complete(profile);

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        var parameters = TaxYearParameters.From(catalog);
        var answered = driver.Walk.Profile;
        var failures = RuleRegistry.All
            .Select(rule => (rule.Id, Case: Text(rule.Evaluate(profile, parameters)), Client: Text(rule.Evaluate(answered, parameters))))
            .Where(result => result.Case != result.Client)
            .Select(result => $"{result.Id}:{Environment.NewLine}  Fall:   {result.Case}{Environment.NewLine}  Client: {result.Client}")
            .ToList();
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>AK-2.4: Ohne Beträge höchstens 12 Karten für den Referenzfall und 25 für jede Persona.</summary>
    [Theory]
    [InlineData("referenzfall", ReferenceCaseLimit)]
    [InlineData("persona-1-nina", PersonaLimit)]
    [InlineData("persona-2-marco-lea", PersonaLimit)]
    [InlineData("persona-3-sara", PersonaLimit)]
    [InlineData("persona-4-luca", PersonaLimit)]
    public void Reference_case_and_personas_need_few_cards(string name, int limit)
    {
        Server.Serve(includesUnverified: true, [.. RepositoryCatalogs.All]);
        Stored(null);
        var page = Open();
        var driver = new QuestionnaireDriver(page, State, RepositoryCatalogs.Of(TaxYear)) { WithAmounts = false };

        driver.Complete(RepositoryCatalogs.CaseProfile(TaxYear, name));

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        Assert.Equal(QuestionnaireStep.TaxYearKey, driver.Cards[0]);
        Assert.True(driver.Cards.Count <= limit, $"{name}: {driver.Cards.Count} Karten, erlaubt sind {limit}: {string.Join(", ", driver.Cards)}.");
    }

    private static string Text(RuleEvaluation evaluation) => JsonSerializer.Serialize(evaluation, Describe);
}
