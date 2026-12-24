using System.Text.Json;

using AngleSharp.Dom;

using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.Resources;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Die Fallbeispiele 2026 über die Bedienelemente (Task 3.2): Jede Person aus den Fällen kommt durch den Fragebogen, und
/// die Antworten im Client ergeben dieselbe Auswertung wie der Fall. Der Referenzfall und die Personas brauchen ohne
/// Beträge wenige Karten (AK-2.4), gezählt mit der Karte zum Steuerjahr, die der Browser zeigt, sobald er zwei Steuerjahre
/// anbietet (RepositoryCatalogs).
/// </summary>
public sealed class CaseDriveTests : QuestionnaireTestContext
{
    private const int TaxYear = RepositoryCatalogs.TaxYear;
    private const int ReferenceCaseLimit = 12;
    private const int PersonaLimit = 25;

    private static readonly JsonSerializerOptions Describe = new() { WriteIndented = false };

    /// <summary>Die Fallbeispiele jedes Steuerjahrs, das welche hat.</summary>
    public static TheoryData<int, string> Cases
    {
        get
        {
            var data = new TheoryData<int, string>();
            foreach (var year in new[] { 2026, 2027 })
            {
                foreach (var name in RepositoryCatalogs.CaseNames(year))
                {
                    data.Add(year, name);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Case_is_answered_through_the_controls_with_the_same_results(int taxYear, string name)
    {
        var catalog = RepositoryCatalogs.Of(taxYear);
        Server.Serve(includesUnverified: true, catalog);
        Stored(null);
        var page = Open();
        var profile = RepositoryCatalogs.CaseProfile(taxYear, name);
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

        // Die Auswertung auf der Seite zeigt Gruppen, Karten und Spalten so, wie sie der Fall ergibt (Task 4.1), dazu die
        // Tipps fürs nächste Jahr mit ihren Quellen (Task 4.1b).
        var texts = Services.GetRequiredService<IStringLocalizer<Texts>>();
        var expected = EvaluationBuilder.Build(catalog, parameters, QuestionFlow.Compile(catalog).Flow!.Walk(profile, parameters), RuleRegistry.All, UiText.Of);
        Assert.Equal(Expected(texts, expected, QuestionFlow.PersonCount(profile) > 1), Rendered(page));
    }

    /// <summary>
    /// AK-2.4: Ohne Beträge höchstens 12 Karten für den Referenzfall und 25 für jede Persona. Seit Spec 002, US-4, hat eine
    /// Karte mehrere Schritte; die Grenze zählt weiter Karten (Plan 002, Abschnitt 8).
    /// </summary>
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
        Assert.True(
            driver.Cards.Count <= limit,
            $"{name}: {driver.Cards.Count} Karten, erlaubt sind {limit}: {string.Join(", ", driver.Cards)}. Schritte ({driver.Steps.Count}): {string.Join(", ", driver.Steps)}.");
    }

    private static string Text(RuleEvaluation evaluation) => JsonSerializer.Serialize(evaluation, Describe);

    private static List<string> Expected(IStringLocalizer<Texts> texts, TaxEvaluation evaluation, bool labelsPersons) =>
    [
        .. evaluation.Groups.Select(group => $"{ValueText.GroupTitle(texts, group.Group)}: {string.Join(" / ", group.Cards.Select(card =>
            $"{ValueText.Format(texts, card.Title)} [{string.Join("; ", card.Scopes.SelectMany(scope => scope.Rows).SelectMany(row => row.Cells).Select(cell => Cell(texts, cell)))}]"))}"),
        .. evaluation.Tips.Count == 0
            ? []
            : new[]
            {
                $"{texts["GroupNextYear"]}: {string.Join(" / ", evaluation.Tips.Select(card =>
                    $"{ValueText.Format(texts, card.Title)} [{string.Join("; ", card.Tips.Select(tip => Tip(texts, tip, labelsPersons)))}] Quellen: {string.Join(", ", card.Sources.Select(source => source.Source.Title))}"))}",
            },
    ];

    private static string Tip(IStringLocalizer<Texts> texts, TipView tip, bool labelsPersons)
    {
        var text = ValueText.Format(texts, tip.Text);
        return UiText.ScopeLabel(texts, tip.Scope, labelsPersons) is { } label ? texts["ScopedTitle", label, text].Value : text;
    }

    private static string Cell(IStringLocalizer<Texts> texts, ResultCell cell)
    {
        var parts = new List<string> { ValueText.Column(texts, cell.Jurisdictions), ValueText.Status(texts, cell.Status) };
        if (cell.Deductible is { } deductible)
        {
            parts.Add($"Abziehbar={ValueText.Amount(texts, deductible)}");
        }

        if (cell.ShowsLimit)
        {
            parts.Add($"Höchstbetrag={ValueText.Amount(texts, cell.Limit!.Value)}");
        }

        if (cell.Calculation is { } calculation)
        {
            parts.Add($"Berechnung={ValueText.Format(texts, calculation)}");
        }

        return string.Join("|", parts);
    }

    private static List<string> Rendered(IRenderedComponent<Fragebogen> page) =>
        [.. page.FindAll(".result-group").Select(group => group.QuerySelector("#gruppe-tipps") is null ? RenderedCards(group) : RenderedTips(group))];

    private static string RenderedCards(IElement group) =>
        $"{group.QuerySelector("h3")!.TextContent}: {string.Join(" / ", group.QuerySelectorAll(".result-card").Select(card =>
            $"{card.QuerySelector("h4")!.TextContent} [{string.Join("; ", card.QuerySelectorAll(".result-cell").Select(cell => string.Join("|", new[] { cell.QuerySelector(".result-cell-head")!.TextContent, cell.QuerySelector(".result-status")!.TextContent }
                .Concat(cell.QuerySelectorAll("dt").Select(dt => $"{dt.TextContent}={dt.NextElementSibling!.TextContent}")))))}]"))}";

    private static string RenderedTips(IElement group) =>
        $"{group.QuerySelector("h3")!.TextContent}: {string.Join(" / ", group.QuerySelectorAll(".result-card").Select(card =>
            $"{card.QuerySelector("h4")!.TextContent} [{string.Join("; ", card.QuerySelectorAll(".tip-list li").Select(li => li.TextContent))}] Quellen: {string.Join(", ", card.QuerySelectorAll(".source-list a").Select(link => link.TextContent))}"))}";
}
