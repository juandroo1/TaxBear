using Microsoft.Extensions.Localization;

using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Questionnaire;
using TaxBear.Web.Client.Resources;

namespace TaxBear.Web.Client.Questionnaire;

/// <summary>Texte und IDs für die Anzeige des Fragebogens; die Texte der Bedienung kommen aus den Ressourcen.</summary>
public static class UiText
{
    /// <summary>
    /// Text aus dem Katalog. Version 1 zeigt Deutsch; Französisch folgt zusammen mit den französischen Texten der Bedienung,
    /// damit eine Seite nie zwei Sprachen mischt.
    /// </summary>
    public static string Of(CatalogText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.De;
    }

    /// <summary>
    /// Hilfetext einer Frage ohne den Hinweis «Optional.»: Den zeigt die Frage schon mit «(optional)». Leer, wenn nichts
    /// anderes bleibt.
    /// </summary>
    public static string? Help(CatalogQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (question.Help is not { } help)
        {
            return null;
        }

        var text = Of(help).Trim();
        if (IsOptional(question) && text.StartsWith(OptionalPrefix, StringComparison.Ordinal))
        {
            text = text[OptionalPrefix.Length..].Trim();
        }

        return text.Length == 0 ? null : text;
    }

    /// <summary>Beträge und Zahlen dürfen leer bleiben (Entscheidungsprotokoll vom 2026-12-14, Task 3.2).</summary>
    public static bool IsOptional(CatalogQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return question.Type is "amount" or "number";
    }

    /// <summary>ID eines Eingabefelds, z. B. <c>q-erwerb-person-1</c>; mit Wert die ID einer Antwortmöglichkeit.</summary>
    public static string Id(FlowQuestion question, Scope scope, string? value = null)
    {
        ArgumentNullException.ThrowIfNull(question);
        var id = $"q-{question.Question.Id}-{scope.ToString().Replace(':', '-')}";
        return value is null ? id : $"{id}-{value}";
    }

    /// <summary>«Person 1», «Kind 2» usw.; bei einer Person ohne Ehegatte keine Bezeichnung.</summary>
    public static string? ScopeLabel(IStringLocalizer<Texts> texts, Scope scope, bool labelsPersons)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return scope.Kind switch
        {
            ScopeKind.Person when labelsPersons => texts["ScopePerson", scope.Number].Value,
            ScopeKind.Child => texts["ScopeChild", scope.Number].Value,
            ScopeKind.SupportedPerson => texts["ScopeSupportedPerson", scope.Number].Value,
            _ => null,
        };
    }

    /// <summary>Titel einer Karte, mit Bezug z. B. «Kind 2: Angaben zum Kind».</summary>
    public static string CardTitle(IStringLocalizer<Texts> texts, VisibleCard card, bool labelsPersons)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(card);
        var title = Of(card.Card.Card.Title);
        return ScopeLabel(texts, card.Scope, labelsPersons) is { } label ? texts["ScopedTitle", label, title] : title;
    }

    public static string Problem(IStringLocalizer<Texts> texts, AnswerProblem problem)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return problem.Kind switch
        {
            ProblemKind.Choose => texts["ErrorChoose"],
            ProblemKind.ChooseAtLeastOne => texts["ErrorChooseAtLeastOne"],
            ProblemKind.YearRequired => texts["ErrorYearRequired"],
            ProblemKind.CountRequired => texts["ErrorCountRequired"],
            ProblemKind.Amount => texts["ErrorAmount"],
            ProblemKind.Integer => texts["ErrorInteger"],
            ProblemKind.YearFormat => texts["ErrorYearFormat"],
            ProblemKind.Range => texts["ErrorRange", Bound(problem.Minimum), Bound(problem.Maximum)],
            ProblemKind.Minimum => texts["ErrorMinimum", Bound(problem.Minimum)],
            ProblemKind.Maximum => texts["ErrorMaximum", Bound(problem.Maximum)],
            _ => texts["ErrorNumber"],
        };
    }

    /// <summary>Eine Antwort für die Übersicht, z. B. «Ja», «CHF 6'000», «nichts davon» oder «keine Angabe».</summary>
    public static string Answer(IStringLocalizer<Texts> texts, FlowQuestion question, FieldValue value)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(question);
        if (value.State == AnswerState.Unknown)
        {
            return texts["Unknown"];
        }

        if (value.State == AnswerState.NotAsked)
        {
            return texts["AnswerNone"];
        }

        return question.Target.Kind switch
        {
            FieldKind.YesNo => value.AsYesNo() ? texts["Yes"] : texts["No"],
            FieldKind.Choice => OptionText(question, value.AsChoice()),
            FieldKind.MultiChoice => value.AsMultiChoice().Count == 0
                ? texts["AnswerNothing"]
                : string.Join(", ", value.AsMultiChoice().Select(name => OptionText(question, name))),
            FieldKind.Amount => texts["AmountValue", NumberText.Format(value.AsNumber(), FieldKind.Amount)],
            _ => NumberText.Format(value.AsNumber(), question.Target.Kind),
        };
    }

    private const string OptionalPrefix = "Optional.";

    private static string OptionText(FlowQuestion question, string value) =>
        question.Question.Options?.FirstOrDefault(option => option.Value == value) is { } option ? Of(option.Text) : value;

    private static string Bound(decimal? value) => value is { } number ? NumberText.Format(number) : string.Empty;
}
