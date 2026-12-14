using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Web.Client;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Fragebogen im Test: interaktiv wie im Browser, mit dem Server aus <see cref="FakeCatalogServer"/>, dem
/// sessionStorage und localStorage aus <see cref="FakeBrowserStorage"/> und dem Titel des Tabs aus
/// <see cref="FakeDocument"/>.
/// </summary>
public abstract class QuestionnaireTestContext : BunitContext
{
    protected const string Key = QuestionnaireState.StorageKey;
    protected const string Loading = "Der Fragebogen wird geladen …";

    protected QuestionnaireTestContext()
    {
        Services.AddTaxBearClientServices();
        Services.AddScoped(_ => Server.CreateClient());
        Services.AddScoped(_ => new QuestionnaireState(Storage));
        Services.AddScoped(_ => new DocumentTitle(Document));
        SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
    }

    internal FakeCatalogServer Server { get; } = new();

    internal FakeBrowserStorage Storage { get; } = new();

    internal FakeDocument Document { get; } = new();

    protected QuestionnaireState State => Services.GetRequiredService<QuestionnaireState>();

    /// <summary>Der Zustand im sessionStorage vor dem Öffnen der Seite; <c>null</c> heisst ohne Eintrag.</summary>
    protected void Stored(string? json) => FakeBrowserStorage.Put(Storage.Tab, json);

    /// <summary>Der Zustand im localStorage vor dem Öffnen der Seite; <c>null</c> heisst ohne Eintrag.</summary>
    protected void StoredOnDevice(string? json) => FakeBrowserStorage.Put(Storage.Device, json);

    /// <summary>Öffnet den Fragebogen und wartet, bis er geladen ist.</summary>
    protected IRenderedComponent<Fragebogen> Open()
    {
        var page = Render<Fragebogen>();
        page.WaitForAssertion(() => Assert.DoesNotContain(page.FindAll("p"), p => p.TextContent == Loading));
        return page;
    }

    /// <summary>Was der Client zuletzt in den sessionStorage geschrieben hat.</summary>
    protected string LastWrite()
    {
        var write = Storage.Calls.Last(call => call.Identifier == $"{FakeBrowserStorage.Session}.setItem");
        Assert.Equal(Key, write.Arguments[0]);
        return Assert.IsType<string>(write.Arguments[1]);
    }

    /// <summary>Wohin der Client zuletzt den Fokus gesetzt hat.</summary>
    protected JSRuntimeInvocation LastFocus() =>
        JSInterop.Invocations.Last(invocation => invocation.Identifier.EndsWith(".focus", StringComparison.Ordinal));

    protected static IElement Button(IRenderedComponent<Fragebogen> page, string text) =>
        page.FindAll("button").Single(button => button.TextContent.Trim() == text);

    protected static string Heading(IRenderedComponent<Fragebogen> page) => page.Find("h2").TextContent.Trim();

    /// <summary>«Weiter»: schickt das Formular der Karte ab, wie die Eingabetaste oder ein Klick im Browser.</summary>
    protected static void Continue(IRenderedComponent<Fragebogen> page) => page.Find("form").Submit();

    protected static IReadOnlyList<string> Errors(IRenderedComponent<Fragebogen> page) =>
        [.. page.FindAll(".error-summary, .field-error").Select(element => element.TextContent.Trim())];
}

/// <summary>
/// Beantwortet den Fragebogen über die Bedienelemente mit den Antworten eines Profils, Karte für Karte, wie eine Person:
/// Kästchen und Optionsfelder anklicken, Zahlen eintippen, dann «Weiter». Welche Karte und welche Fragen sichtbar sind,
/// liest der Treiber aus dem Durchgang mit den Antworten im Zustand des Clients.
/// </summary>
internal sealed class QuestionnaireDriver
{
    private readonly IRenderedComponent<Fragebogen> page;
    private readonly QuestionnaireState state;
    private readonly QuestionFlow flow;
    private readonly TaxYearParameters parameters;
    private readonly int taxYear;

    public QuestionnaireDriver(IRenderedComponent<Fragebogen> page, QuestionnaireState state, TaxYearCatalog catalog)
    {
        this.page = page;
        this.state = state;
        flow = QuestionFlow.Compile(catalog).Flow ?? throw new InvalidOperationException("Die Fragen des Katalogs haben Fehler.");
        parameters = TaxYearParameters.From(catalog);
        taxYear = catalog.TaxYear;
    }

    /// <summary>Die Stellen, an denen die Person «Weiter» gedrückt hat, in ihrer Reihenfolge.</summary>
    public List<string> Cards { get; } = [];

    /// <summary>Der Durchgang mit den Antworten im Zustand des Clients.</summary>
    public QuestionWalk Walk => flow.Walk(state.Answers, parameters);

    /// <summary>Beim Durchgang ohne Beträge lässt der Treiber die Betragsfelder leer (AK-2.4).</summary>
    public bool WithAmounts { get; init; } = true;

    /// <summary>Beantwortet jede Karte und drückt «Weiter», bis zur Übersicht oder zum Ende.</summary>
    public void Complete(TaxpayerProfile profile)
    {
        while (state.Position is not (QuestionnaireStep.OverviewKey or QuestionnaireStep.ExitKey))
        {
            Step(profile);
        }
    }

    /// <summary>Beantwortet Karten und drückt «Weiter», bis die Stelle die Bedingung erfüllt.</summary>
    public void AnswerUntil(TaxpayerProfile profile, Func<string, bool> stop)
    {
        while (!stop(state.Position ?? string.Empty))
        {
            Assert.False(state.Position is QuestionnaireStep.OverviewKey or QuestionnaireStep.ExitKey, "Die gesuchte Karte kommt nicht.");
            Step(profile);
        }
    }

    private void Step(TaxpayerProfile profile)
    {
        Assert.True(Cards.Count < 200, "Der Fragebogen endet nicht.");
        var position = state.Position ?? throw new InvalidOperationException("Der Fragebogen hat keine Stelle.");
        Cards.Add(position);
        if (position == QuestionnaireStep.TaxYearKey)
        {
            page.Find(string.Create(CultureInfo.InvariantCulture, $"#steuerjahr-{taxYear}")).Change(true);
        }
        else
        {
            AnswerCard(profile);
        }

        page.Find("form").Submit();
        var errors = page.FindAll(".field-error").Select(element => $"{element.Id}: {element.TextContent.Trim()}");
        Assert.True(state.Position != position, $"«Weiter» bleibt auf {position}: {string.Join(" | ", errors)}");
    }

    /// <summary>Beantwortet die Fragen der aktuellen Karte; erscheinen dabei Folgefragen, auch diese.</summary>
    public void AnswerCard(TaxpayerProfile profile)
    {
        var answered = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            var card = Walk.Cards.Single(candidate => QuestionnaireStep.CardKey(candidate) == state.Position);
            if (card.Questions.FirstOrDefault(question => answered.Add(question.Question.Id)) is not { } question)
            {
                return;
            }

            Answer(card, question, profile);
        }
    }

    private void Answer(VisibleCard card, FlowQuestion question, TaxpayerProfile profile)
    {
        var scope = card.Scope;
        var id = UiText.Id(question, scope);
        if (question.Target.Kind == FieldKind.List)
        {
            var count = AnswerModel.Items(profile, question.Target.ItemKind!.Value).Count;
            page.Find($"#{id}").Change(count.ToString(CultureInfo.InvariantCulture));
            return;
        }

        var value = ProfileEdits.Get(profile, scope, question.Target, taxYear);
        if (value.State == AnswerState.NotAsked || (question.Target.Kind == FieldKind.Amount && !WithAmounts))
        {
            return;
        }

        if (value.State == AnswerState.Unknown)
        {
            page.Find($"#{UiText.Id(question, scope, ProfileJson.UnknownValue)}").Change(true);
            return;
        }

        switch (question.Target.Kind)
        {
            case FieldKind.YesNo when QuestionnaireSession.IsTopic(card, question):
                if (value.AsYesNo())
                {
                    page.Find($"#{id}").Change(true);
                }

                break;
            case FieldKind.YesNo:
                page.Find($"#{UiText.Id(question, scope, value.AsYesNo() ? "true" : "false")}").Change(true);
                break;
            case FieldKind.Choice:
                page.Find($"#{UiText.Id(question, scope, value.AsChoice())}").Change(true);
                break;
            case FieldKind.MultiChoice:
                foreach (var name in value.AsMultiChoice())
                {
                    page.Find($"#{UiText.Id(question, scope, name)}").Change(true);
                }

                break;
            default:
                page.Find($"#{id}").Change(NumberText.Format(value.AsNumber(), question.Target.Kind));
                break;
        }
    }
}
