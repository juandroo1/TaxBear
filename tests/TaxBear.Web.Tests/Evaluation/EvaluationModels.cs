using AngleSharp.Dom;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Questionnaire;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>Erfundene Teile einer Auswertung und Hilfen zum Lesen der Karten, für die Tests der Auswertung und der Checkliste.</summary>
internal static class EvaluationModels
{
    public static readonly JurisdictionId Be = JurisdictionId.Be;
    public static readonly JurisdictionId Ch = JurisdictionId.Ch;

    /// <summary>Eine Spalte als Text, z. B. «Kanton|Wahrscheinlich möglich|Abziehbar=CHF 7'258».</summary>
    public static string Describe(IElement cell) =>
        string.Join(
            "|",
            new[] { cell.QuerySelector(".result-cell-head")!.TextContent, cell.QuerySelector(".result-status")!.TextContent }
                .Concat(cell.QuerySelectorAll("dt").Select(dt => $"{dt.TextContent}={dt.NextElementSibling!.TextContent}")));

    public static string Normalized(IElement element) => string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static TaxEvaluation One(DeductionCard card) => new(2026, [new CardGroup(card.Group, [card])], []);

    public static DeductionCard Card(string id, ResultGroup group = ResultGroup.Likely) =>
        new(Deduction(id), group, false, null, Text($"Titel {id}"), Text($"Kurz {id}"), [], [], [], null, null, null, [], []);

    public static ScopeBlock Block(Scope scope, params TaxKindRow[] rows) => new(scope, rows, [], []);

    public static TaxKindRow Row(TaxKind taxKind, params ResultCell[] cells) => new(taxKind, cells);

    public static ResolvedText Text(string text) => new([TextSegment.Literal(text)]);

    public static CatalogDeduction Deduction(string id, bool verified = true) =>
        new(id, "deduction", new CatalogText(id), new CatalogText(id), "person", new Dictionary<string, CatalogDeductionJurisdiction>(), null, null, null, null, null, null, null, null, null, verified, []);

    public static FlowQuestion Question(string id, string target, string text) =>
        new(0, new CatalogQuestion(id, "karte", "yes_no", new CatalogText(text), null, target, null, null, null, true, null), AnswerModel.Find(target)!, null);
}
