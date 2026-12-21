using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Questionnaire;
using TaxBear.Tests.Shared;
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

    /// <summary>
    /// Wohin der Client zuletzt den Fokus gesetzt hat. Gelesen auf dem Dispatcher des Renderers: Nach einer Antwort des
    /// Servers setzt eine Komponente den Fokus in <c>OnAfterRenderAsync</c>, während der Test nach dem Render schon
    /// weiterläuft; der Dispatcher wartet, bis sie damit fertig ist, und die Liste ändert sich nicht beim Lesen.
    /// </summary>
    protected JSRuntimeInvocation LastFocus() =>
        Renderer.Dispatcher
            .InvokeAsync(() => JSInterop.Invocations.Last(invocation => invocation.Identifier.EndsWith(".focus", StringComparison.Ordinal)))
            .GetAwaiter()
            .GetResult();

    protected static IElement Button(IRenderedComponent<Fragebogen> page, string text) =>
        page.FindAll("button").Single(button => button.TextContent.Trim() == text);

    /// <summary>Die erste Überschrift: in einem Schritt die Frage, sonst z. B. «Deine Auswertung».</summary>
    protected static string Heading(IRenderedComponent<Fragebogen> page) => page.Find("h2").TextContent.Trim();

    /// <summary>Die Stelle oben im Schritt, z. B. «Haushalt, Frage 2 von 4»; beim Ende und bei der Auswertung leer.</summary>
    protected static string Position(IRenderedComponent<Fragebogen> page) =>
        page.FindAll(".step-position").SingleOrDefault()?.TextContent.Trim() ?? string.Empty;

    /// <summary>«Weiter»: schickt das Formular des Schritts ab, wie die Eingabetaste oder ein Klick im Browser.</summary>
    protected static void Continue(IRenderedComponent<Fragebogen> page) => page.Find("form").Submit();

    protected static IReadOnlyList<string> Errors(IRenderedComponent<Fragebogen> page) =>
        [.. page.FindAll(".error-summary, .field-error").Select(element => element.TextContent.Trim())];
}

/// <summary>
/// Beantwortet den Fragebogen über die Bedienelemente mit den Antworten eines Profils, Schritt für Schritt, wie eine Person:
/// Kästchen und Optionsfelder anklicken, Zahlen eintippen, dann «Weiter». Welcher Schritt und welche Fragen sichtbar sind,
/// liest der Treiber aus dem Durchgang mit den Antworten im Zustand des Clients. Auf Wunsch hält er dabei das Drehbuch für
/// die E2E-Tests fest (Task 001/4.3; Spec 002, Task 4.4).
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

    /// <summary>Die Schritte, in denen die Person «Weiter» gedrückt hat, in ihrer Reihenfolge.</summary>
    public List<string> Steps { get; } = [];

    /// <summary>
    /// Die Karten dieser Schritte in ihrer Reihenfolge, je einmal, z. B. <c>steuerjahr</c> und <c>haushalt@household</c>;
    /// AK-2.4 zählt Karten.
    /// </summary>
    public IReadOnlyList<string> Cards => [.. Steps.Select(QuestionnaireStep.CardKeyOf).Distinct(StringComparer.Ordinal)];

    /// <summary>Der Durchgang mit den Antworten im Zustand des Clients.</summary>
    public QuestionWalk Walk => flow.Walk(state.Answers, parameters);

    /// <summary>Beim Durchgang ohne Beträge lässt der Treiber die Betragsfelder leer (AK-2.4).</summary>
    public bool WithAmounts { get; init; } = true;

    /// <summary>
    /// Hält je Karte ihre Schritte für die Drehbücher der E2E-Tests fest, je Schritt die Stelle oben in der Karte und die
    /// Klicks bzw. Eingaben (Task 001/4.3); ohne Liste hält der Treiber nichts fest.
    /// </summary>
    public List<ScriptCard>? Script { get; init; }

    /// <summary>
    /// Eindeutige Testwerte für den Datenschutztest (Task 001/4.3): Der Treiber gibt sie der Reihe nach statt der Beträge des
    /// Falls ein. Ohne Werte gibt er die Beträge des Falls ein.
    /// </summary>
    public Queue<decimal>? TestAmounts { get; init; }

    // Die Klicks und Eingaben im aktuellen Schritt, solange der Treiber das Drehbuch festhält.
    private List<string>? actions;

    /// <summary>Beantwortet jeden Schritt und drückt «Weiter», bis zur Übersicht oder zum Ende.</summary>
    public void Complete(TaxpayerProfile profile)
    {
        while (state.Position is not (QuestionnaireStep.OverviewKey or QuestionnaireStep.ExitKey))
        {
            Step(profile);
        }
    }

    /// <summary>Beantwortet Schritte und drückt «Weiter», bis die Stelle die Bedingung erfüllt.</summary>
    public void AnswerUntil(TaxpayerProfile profile, Func<string, bool> stop)
    {
        while (!stop(state.Position ?? string.Empty))
        {
            Assert.False(state.Position is QuestionnaireStep.OverviewKey or QuestionnaireStep.ExitKey, "Die gesuchte Stelle kommt nicht.");
            Step(profile);
        }
    }

    private void Step(TaxpayerProfile profile)
    {
        Assert.True(Steps.Count < 500, "Der Fragebogen endet nicht.");
        var position = state.Position ?? throw new InvalidOperationException("Der Fragebogen hat keine Stelle.");
        Steps.Add(position);
        var shown = page.Find(".step-position").TextContent.Trim();
        actions = Script is null ? null : [];
        if (position == QuestionnaireStep.TaxYearKey)
        {
            Check(string.Create(CultureInfo.InvariantCulture, $"steuerjahr-{taxYear}"));
        }
        else
        {
            AnswerStep(profile);
        }

        page.Find("form").Submit();
        var errors = page.FindAll(".field-error").Select(element => $"{element.Id}: {element.TextContent.Trim()}");
        Assert.True(state.Position != position, $"«Weiter» bleibt auf {position}: {string.Join(" | ", errors)}");
        if (Script is { } script)
        {
            var card = QuestionnaireStep.CardKeyOf(position);
            var step = new ScriptStep(position, shown, actions!);
            if (script.Count > 0 && script[^1].Key == card)
            {
                script[^1] = script[^1] with { Steps = [.. script[^1].Steps, step] };
            }
            else
            {
                script.Add(new ScriptCard(card, [step]));
            }
        }

        actions = null;
    }

    /// <summary>Beantwortet die Fragen des aktuellen Schritts: eine Frage oder, bei einer Themenwahl, alle Themen.</summary>
    public void AnswerStep(TaxpayerProfile profile)
    {
        var step = CurrentSteps().Single(candidate => QuestionnaireStep.KeyOf(candidate) == state.Position);
        foreach (var question in step.Questions)
        {
            Answer(step.Card, question, profile);
        }
    }

    private IEnumerable<CardStep> CurrentSteps() => Walk.Cards.SelectMany(CardSteps.Of);

    private void Answer(VisibleCard card, FlowQuestion question, TaxpayerProfile profile)
    {
        var scope = card.Scope;
        var id = UiText.Id(question, scope);
        if (question.Target.Kind == FieldKind.List)
        {
            var count = AnswerModel.Items(profile, question.Target.ItemKind!.Value).Count;
            Fill(id, count.ToString(CultureInfo.InvariantCulture));
            return;
        }

        var value = ProfileEdits.Get(profile, scope, question.Target, taxYear);
        if (value.State == AnswerState.NotAsked || (question.Target.Kind == FieldKind.Amount && !WithAmounts))
        {
            return;
        }

        if (value.State == AnswerState.Unknown)
        {
            Check(UiText.Id(question, scope, ProfileJson.UnknownValue));
            return;
        }

        switch (question.Target.Kind)
        {
            case FieldKind.YesNo when CardSteps.IsTopic(card.Card, question):
                if (value.AsYesNo())
                {
                    Check(id);
                }

                break;
            case FieldKind.YesNo:
                Check(UiText.Id(question, scope, value.AsYesNo() ? "true" : "false"));
                break;
            case FieldKind.Choice:
                Check(UiText.Id(question, scope, value.AsChoice()));
                break;
            case FieldKind.MultiChoice:
                foreach (var name in value.AsMultiChoice())
                {
                    Check(UiText.Id(question, scope, name));
                }

                break;
            case FieldKind.Amount when TestAmounts is { } testAmounts:
                Fill(id, NumberText.Format(testAmounts.Dequeue(), FieldKind.Amount));
                break;
            default:
                Fill(id, NumberText.Format(value.AsNumber(), question.Target.Kind));
                break;
        }
    }

    /// <summary>Kreuzt ein Kästchen oder Optionsfeld an.</summary>
    private void Check(string id)
    {
        page.Find($"#{id}").Change(true);
        actions?.Add(ScriptAction.Check(id));
    }

    /// <summary>Tippt einen Text in ein Eingabefeld.</summary>
    private void Fill(string id, string text)
    {
        page.Find($"#{id}").Change(text);
        actions?.Add(ScriptAction.Fill(id, text));
    }
}
