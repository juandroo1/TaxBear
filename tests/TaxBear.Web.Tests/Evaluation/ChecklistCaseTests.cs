using AngleSharp.Dom;

using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.Resources;
using TaxBear.Web.Tests.Questionnaire;

using static TaxBear.Web.Tests.Evaluation.EvaluationModels;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>
/// AK-4.2 an allen Fallbeispielen 2026 (Task 4.2): Die Checkliste zeigt dieselben Gruppen, Abzüge, Vermerke, Spalten mit
/// Beträgen, Orte, Ziffern, Belege, Quellen und Tipps wie die Auswertung, dazu die Adressen der Quellen. Sie enthält keinen
/// Text aus Kurzbeschreibungen, Berechnungen, offenen Punkten, Fragen mit «Weiss nicht» und Bedingungen, weil diese
/// Antworten aus dem Fragebogen wiederholen können.
/// </summary>
public sealed class ChecklistCaseTests : QuestionnaireTestContext
{
    private const int TaxYear = RepositoryCatalogs.TaxYear;

    private static readonly TaxYearCatalog Catalog = RepositoryCatalogs.Of(TaxYear);
    private static readonly TaxYearParameters Parameters = TaxYearParameters.From(Catalog);
    private static readonly QuestionFlow Flow = QuestionFlow.Compile(Catalog).Flow!;

    public static TheoryData<string> Cases => RepositoryCatalogs.CaseNames(TaxYear);

    private IStringLocalizer<Texts> T => Services.GetRequiredService<IStringLocalizer<Texts>>();

    [Theory]
    [MemberData(nameof(Cases))]
    public void Checklist_shows_what_the_evaluation_shows_but_no_answers(string name)
    {
        var walk = Flow.Walk(RepositoryCatalogs.CaseProfile(TaxYear, name), Parameters);
        var evaluation = EvaluationBuilder.Build(Catalog, Parameters, walk, RuleRegistry.All, UiText.Of);
        var labelsPersons = QuestionFlow.PersonCount(walk.Profile) > 1;
        Assert.True(evaluation.HasResults);

        var shown = Render<EvaluationView>(parameters => parameters
                .Add(view => view.Evaluation, evaluation)
                .Add(view => view.LabelsPersons, labelsPersons)
                .Add(view => view.OnChange, _ => { })
                .Add(view => view.OnChecklist, () => { })
                .Add(view => view.OpenCards, new HashSet<string>(StringComparer.Ordinal)))
            .Find("section.evaluation");
        var printed = Render<ChecklistView>(parameters => parameters
                .Add(view => view.Evaluation, evaluation)
                .Add(view => view.LabelsPersons, labelsPersons)
                .Add(view => view.IncludesUnverified, true)
                .Add(view => view.Ticked, new HashSet<string>(StringComparer.Ordinal))
                .Add(view => view.OnBack, () => { }))
            .Find("section.print-checklist");

        // Ohne «Fehlt ein Abzug?» und ohne «Fehler melden»: Meldungen gibt es nur am Bildschirm (Task 5.2).
        Assert.Equal(Texts(shown, ".result-group > h3"), Texts(printed, "h3"));
        Assert.Equal(shown.QuerySelectorAll(".result-card").Length, shown.QuerySelectorAll(".result-card .feedback").Length);
        Assert.Empty(printed.QuerySelectorAll(".feedback, .feedback-missing, form, textarea"));
        var cards = shown.QuerySelectorAll(".result-card").ToList();
        var prints = printed.QuerySelectorAll(".print-card").ToList();
        Assert.Equal(cards.Select(card => card.QuerySelector("h4")!.TextContent), prints.Select(print => print.QuerySelector("h4")!.TextContent));
        foreach (var (card, print) in cards.Zip(prints))
        {
            Assert.Equal(Texts(card, ".result-notes li"), Texts(print, ".result-notes li"));
            Assert.Equal(Texts(card, ".result-scope h5"), Texts(print, ".result-scope h5"));
            Assert.Equal(Texts(card, ".result-row-label"), Texts(print, ".result-row-label"));
            Assert.Equal(card.QuerySelectorAll(".result-cell").Select(Amounts), print.QuerySelectorAll(".result-cell").Select(Amounts));
            Assert.Equal(Texts(card, ".location li"), Texts(print, ".location li"));
            Assert.Equal(After(card, "Ziffer in der Veranlagungsverfügung"), After(print, "Ziffer in der Veranlagungsverfügung"));
            Assert.Equal(After(card, "Belege"), After(print, "Belege"));
            // Posten des Geschäftsaufwands: derselbe Titel, in der Checkliste mit dem Vermerk zur Quelle, und dieselben Belege.
            var items = Texts(card, ".checklist-title");
            Assert.Equal(items.Count, print.QuerySelectorAll(".checklist-title").Length);
            Assert.All(items.Zip(Texts(print, ".checklist-title")), pair => Assert.StartsWith(pair.First, pair.Second, StringComparison.Ordinal));
            Assert.Equal(ItemDocuments(card, ".checklist-documents + .statement-list"), ItemDocuments(print, ".checklist-documents + .document-checks"));
            Assert.Equal(Texts(card, ".tip-list li"), Texts(print, ".tip-list li"));
            Assert.Equal(Texts(card, ".source-list a"), Texts(print, ".source-list a"));
            Assert.Equal(Texts(card, ".source-meta"), Texts(print, ".source-meta"));
            var addresses = card.QuerySelectorAll(".source-list a").Select(link => link.GetAttribute("href")!).ToList();
            Assert.Equal(addresses, print.QuerySelectorAll(".source-list a").Select(link => link.GetAttribute("href")));
            Assert.Equal(addresses, Texts(print, ".source-url"));
        }

        var text = Normalized(printed);
        var forbidden = Answers(evaluation).Where(answer => text.Contains(answer, StringComparison.Ordinal)).ToList();
        Assert.True(forbidden.Count == 0, $"Die Checkliste zeigt: {string.Join(" | ", forbidden)}");
    }

    /// <summary>Texte, die Antworten wiederholen können und deshalb nur in der Auswertung stehen.</summary>
    private IEnumerable<string> Answers(TaxEvaluation evaluation)
    {
        foreach (var card in evaluation.Groups.SelectMany(group => group.Cards))
        {
            if (card.Summary is { } summary)
            {
                yield return ValueText.Format(T, summary);
            }

            foreach (var scope in card.Scopes)
            {
                foreach (var cell in scope.Rows.SelectMany(row => row.Cells).Where(cell => cell.Calculation is not null))
                {
                    yield return ValueText.Format(T, cell.Calculation!);
                }

                foreach (var message in scope.Messages)
                {
                    yield return ValueText.Format(T, message.Text);
                }

                foreach (var open in scope.OpenAnswers.Where(open => open.Question is not null))
                {
                    yield return UiText.Of(open.Question!.Question.Text);
                }
            }

            foreach (var condition in card.Conditions)
            {
                yield return ValueText.Format(T, condition.Text);
            }

            foreach (var item in card.Items)
            {
                yield return ValueText.Format(T, item.Text);
                foreach (var detail in item.Details)
                {
                    yield return ValueText.Format(T, detail.Text);
                }
            }
        }
    }

    /// <summary>Eine Spalte ohne «Berechnung»: Kopf, Status, «Abziehbar» und «Höchstbetrag».</summary>
    private static string Amounts(IElement cell) =>
        string.Join(
            "|",
            new[] { cell.QuerySelector(".result-cell-head")!.TextContent, cell.QuerySelector(".result-status")!.TextContent }
                .Concat(cell.QuerySelectorAll("dt")
                    .Where(dt => dt.TextContent != "Berechnung")
                    .Select(dt => $"{dt.TextContent}={dt.NextElementSibling!.TextContent}")));

    /// <summary>Was unter der Überschrift steht, z. B. die Belege eines Abzugs.</summary>
    private static List<string> After(IElement card, string heading) =>
        card.QuerySelectorAll("h5").Where(h5 => h5.TextContent == heading)
            .Select(h5 => h5.NextElementSibling!)
            .SelectMany(next => next.Children.Length > 0 && next.LocalName == "ul" ? next.Children.Select(Normalized) : [Normalized(next)])
            .ToList();

    private static List<string> ItemDocuments(IElement card, string list) =>
        [.. card.QuerySelectorAll(".checklist-items > li").Select(item => string.Join("|", item.QuerySelectorAll($"{list} li").Select(Normalized)))];

    private static List<string> Texts(IElement root, string selector) => [.. root.QuerySelectorAll(selector).Select(Normalized)];
}
