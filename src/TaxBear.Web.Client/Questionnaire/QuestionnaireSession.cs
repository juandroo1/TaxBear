using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Statistics;
using TaxBear.Web.Client.Catalogs;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Client.Questionnaire;

/// <summary>Art einer Stelle im Fragebogen: Karte zum Steuerjahr, Schritt mit einer Frage, Ende oder Übersicht.</summary>
public enum StepKind
{
    TaxYear,
    Question,
    Exit,
    Overview,
}

/// <summary>
/// Eine Stelle im Fragebogen; bei einem Schritt mit einer Frage der Schritt mit seiner Karte (Spec 002, AK-4.2). Eine
/// Themenwahl ist ein Schritt mit allen Themen.
/// </summary>
public sealed record QuestionnaireStep(StepKind Kind, CardStep? Step = null)
{
    public const string TaxYearKey = "steuerjahr";
    public const string ExitKey = "ende";
    public const string OverviewKey = "uebersicht";

    /// <summary>
    /// Der Schlüssel der Themenwahl nach dem Schlüssel der Karte, z. B. <c>themen@person:1#themenwahl</c>; keine Frage
    /// eines Katalogs heisst so (Plan 002, Entscheidungsprotokoll vom 2026-12-21).
    /// </summary>
    public const string TopicChoiceId = "themenwahl";

    public static QuestionnaireStep TaxYear { get; } = new(StepKind.TaxYear);

    public static QuestionnaireStep Exit { get; } = new(StepKind.Exit);

    public static QuestionnaireStep Overview { get; } = new(StepKind.Overview);

    /// <summary>Die Karte eines Schritts mit einer Frage, mit den sichtbaren Fragen für ihren Bezug; sonst <c>null</c>.</summary>
    public VisibleCard? Card => Step?.Card;

    /// <summary>Schlüssel der Stelle, z. B. <c>erwerb@person:1#nettolohn</c>; so steht sie im sessionStorage.</summary>
    public string Key => Kind switch
    {
        StepKind.TaxYear => TaxYearKey,
        StepKind.Exit => ExitKey,
        StepKind.Overview => OverviewKey,
        _ => KeyOf(Step!),
    };

    /// <summary>
    /// Schlüssel einer Karte für ihren Bezug, z. B. <c>erwerb@person:1</c>. So hiessen die Stellen vor Spec 002, US-4; ein
    /// Schritt trägt ihn vor «#».
    /// </summary>
    public static string CardKey(VisibleCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return $"{card.Card.Card.Id}@{card.Scope}";
    }

    /// <summary>Schlüssel eines Schritts: der Schlüssel der Karte, «#» und die ID der Frage bzw. «themenwahl».</summary>
    public static string KeyOf(CardStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return $"{CardKey(step.Card)}#{step.Question?.Question.Id ?? TopicChoiceId}";
    }

    /// <summary>Schlüssel des Schritts, der eine Frage einer Karte zeigt; bei einem Thema die Themenwahl.</summary>
    public static string KeyOf(VisibleCard card, FlowQuestion question)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(question);
        return $"{CardKey(card)}#{(CardSteps.IsTopic(card.Card, question) ? TopicChoiceId : question.Question.Id)}";
    }

    /// <summary>Der Schlüssel der Karte zu einem Schlüssel: alles vor «#», ohne «#» der Schlüssel selbst.</summary>
    public static string CardKeyOf(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var hash = key.IndexOf('#', StringComparison.Ordinal);
        return hash < 0 ? key : key[..hash];
    }
}

/// <summary>Was an einer Antwort fehlt oder nicht stimmt; den Text dazu wählt die Seite aus den Ressourcen.</summary>
public enum ProblemKind
{
    Choose,
    ChooseAtLeastOne,
    YearRequired,
    CountRequired,
    Amount,
    Integer,
    Number,
    YearFormat,
    Range,
    Minimum,
    Maximum,
}

/// <summary>Ein Hinweis zu einer Antwort; bei Grenzen mit Minimum und Maximum.</summary>
public readonly record struct AnswerProblem(ProblemKind Kind, decimal? Minimum = null, decimal? Maximum = null);

/// <summary>Die Stelle einer Frage in ihrer Karte für «Haushalt, Frage 2 von 4» (Spec 002, AK-4.3).</summary>
public readonly record struct StepPosition(VisibleCard Card, int Number, int Total);

/// <summary>
/// Ablauf des Fragebogens im Client (Task 001/3.2; Spec 002, US-4): Er verbindet die geladenen Kataloge mit dem Zustand im
/// sessionStorage. Die Karten kommen aus <see cref="QuestionFlow.Walk"/>, ihre Schritte aus <see cref="CardSteps.Of"/>: je
/// Schritt eine Frage, bei einer Themenwahl alle Themen. Davor steht die Karte zum Steuerjahr, wenn der Server mehrere
/// Steuerjahre anbietet. «Weiter» prüft die Frage des Schritts (Plan 001, Entscheidungsprotokoll vom 2026-12-14): Ja/Nein,
/// Auswahl, Jahr und Anzahl brauchen eine Antwort, Beträge und Zahlen nicht; nicht angekreuzte Themen heissen «Nein», eine
/// Mehrfachauswahl ohne Kreuz «nichts davon».
/// Sobald die Karten für den Haushalt abgeschlossen sind, führt «Zur Auswertung» aus jedem Schritt zur Auswertung; offene
/// Fragen gelten dort als «weiss nicht» (Spec 002, AK-4.4).
/// </summary>
public sealed class QuestionnaireSession
{
    private readonly QuestionnaireState state;
    private readonly Action<string> report;
    private readonly Dictionary<string, string> drafts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AnswerProblem> problems = new(StringComparer.Ordinal);

    /// <param name="catalogs">Die Kataloge aller angebotenen Steuerjahre.</param>
    /// <param name="state">Der Zustand im Speicher des Browsers.</param>
    /// <param name="report">
    /// Schickt eine Nachricht für die Nutzungszahlen (Task 001/5.3, Spec 001, AK-8.3): «started» nach dem ersten
    /// erfolgreichen «Weiter», «completed», wenn die Person zum ersten Mal die Übersicht oder das Ende erreicht; je
    /// Fragebogen höchstens einmal.
    /// </param>
    public QuestionnaireSession(LoadedCatalogs catalogs, QuestionnaireState state, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(report);
        if (catalogs.Years.Count == 0)
        {
            throw new ArgumentException("Ohne angebotenes Steuerjahr gibt es keinen Fragebogen.", nameof(catalogs));
        }

        Catalogs = catalogs;
        this.state = state;
        this.report = report;

        if (!OffersYearChoice)
        {
            state.SetTaxYear(catalogs.Years[0].TaxYear);
        }
        else if (catalogs.Find(state.TaxYear) is null)
        {
            state.SetTaxYear(null);
        }

        Recompute();
        Current = Resolve(state.Position);
        state.SetPosition(Current.Key);
    }

    public LoadedCatalogs Catalogs { get; }

    /// <summary>Bietet der Server mehrere Steuerjahre an, wählt die Person eines auf der ersten Karte.</summary>
    public bool OffersYearChoice => Catalogs.Years.Count > 1;

    /// <summary>Das gewählte Steuerjahr; <c>null</c>, solange die Person keines gewählt hat.</summary>
    public LoadedTaxYear? Year => Catalogs.Find(state.TaxYear);

    /// <summary>Das Steuerjahr der Fragen: das gewählte oder, vor der Wahl, das erste angebotene.</summary>
    public LoadedTaxYear FlowYear => Year ?? Catalogs.Years[0];

    /// <summary>Der Durchgang mit den aktuellen Antworten: sichtbare Karten, Ende und Profil für die Regeln.</summary>
    public QuestionWalk Walk { get; private set; } = null!;

    /// <summary>
    /// Die Karte zum Steuerjahr, falls es eine gibt, und die Schritte der sichtbaren Fragekarten; ohne Ende und Übersicht.
    /// </summary>
    public IReadOnlyList<QuestionnaireStep> Steps { get; private set; } = [];

    public QuestionnaireStep Current { get; private set; }

    /// <summary>Nummer des aktuellen Schritts im ganzen Fragebogen für den Balken; <c>null</c> beim Ende und bei der Übersicht.</summary>
    public int? Number => Current.Kind is StepKind.TaxYear or StepKind.Question ? IndexOf(Current.Key) + 1 : null;

    /// <summary>Zahl der Schritte im ganzen Fragebogen, mit der Karte zum Steuerjahr.</summary>
    public int Total => Steps.Count;

    /// <summary>
    /// Die Stelle der aktuellen Frage in ihrer Karte, z. B. Frage 2 von 4 auf «Haushalt»; <c>null</c> ohne Frage, also bei
    /// der Karte zum Steuerjahr, beim Ende und bei der Übersicht.
    /// </summary>
    public StepPosition? PositionInCard
    {
        get
        {
            if (Current.Card is not { } card)
            {
                return null;
            }

            var cardKey = QuestionnaireStep.CardKey(card);
            var ofCard = Steps.Where(step => step.Card is { } other && QuestionnaireStep.CardKey(other) == cardKey).ToList();
            return new StepPosition(card, ofCard.FindIndex(step => step.Key == Current.Key) + 1, ofCard.Count);
        }
    }

    /// <summary>Hinweise zum aktuellen Schritt nach «Weiter»; leer, solange alles stimmt.</summary>
    public IReadOnlyDictionary<string, AnswerProblem> Problems => problems;

    public bool CanGoBack => Current.Kind switch
    {
        StepKind.Exit or StepKind.Overview => Steps.Count > 0,
        _ => IndexOf(Current.Key) > 0,
    };

    /// <summary>
    /// «Zur Auswertung» gibt es in jedem Schritt, sobald ein Steuerjahr gewählt ist, der Fragebogen nicht endet und die
    /// Schritte der Karten für den Haushalt abgeschlossen sind (Spec 002, AK-4.4; Plan 002, Abschnitt 8). Davor gibt es ihn
    /// nur, wenn danach alle Schritte abgeschlossen sind, z. B. nach «Ändern». Abgeschlossen heisst besucht, mit allen
    /// nötigen Antworten.
    /// </summary>
    public bool CanGoToOverview =>
        Current.Kind is StepKind.TaxYear or StepKind.Question
        && Year is not null
        && Walk.Exit is null
        && (HouseholdComplete || Steps.Skip(IndexOf(Current.Key) + 1).All(IsComplete));

    /// <summary>
    /// Sind die Schritte vor der ersten Karte für eine Person, ein Kind oder eine unterstützte Person abgeschlossen, mit der
    /// Karte zum Steuerjahr? Das folgt aus der Reihenfolge der Karten, heute «Steuerpflicht» und «Haushalt» (Plan 002,
    /// Abschnitt 8). Ohne solche Karte gilt das für alle Schritte.
    /// </summary>
    private bool HouseholdComplete =>
        Steps.TakeWhile(step => step.Card is null || step.Card.Scope.Kind == ScopeKind.Household).All(IsComplete);

    /// <summary>Personen bekommen nur bei Ehepaaren eine Nummer; Kinder und unterstützte Personen immer.</summary>
    public bool LabelsPersons => QuestionFlow.PersonCount(Walk.Profile) > 1;

    /// <summary>
    /// Die Auswertung mit dem Profil des Fragebogens, gerechnet im Browser ohne Requests (Plan 001, Entscheidungsprotokoll
    /// vom 2026-12-14, Task 4.1). Sie nutzt den Katalog, mit dem der Fragebogen läuft; dessen Abzüge liest sie beim ersten
    /// Mal aus der Antwort des Servers (Plan 001, Entscheidungsprotokoll vom 2026-12-15, Task 5.4b). Offene Fragen (siehe
    /// <see cref="IsOpen"/>) ergänzt sie mit «weiss nicht», Beträge bleiben leer; gespeichert wird davon nichts (Spec 002,
    /// AK-4.4; Plan 002, Abschnitt 8).
    /// </summary>
    /// <exception cref="CatalogLoadException">Die Abzüge des Steuerjahrs lassen sich nicht lesen.</exception>
    public TaxEvaluation Evaluate()
    {
        var (catalog, parameters) = FlowYear.ForEvaluation();
        var filled = OpenQuestions.Fill(FlowYear.Flow, state.Answers, FlowYear.Parameters, (card, question) => !IsOpen(card, question));
        return EvaluationBuilder.Build(catalog, parameters, filled.Walk, RuleRegistry.All, UiText.Of, filled.Open);
    }

    /// <summary>
    /// Ist die Frage offen? Ihr Schritt ist nicht besucht, oder sie hat keine gültige Antwort, oder ein Thema hat kein Kreuz
    /// (Plan 002, Entscheidungsprotokoll vom 2026-12-21). Ein leerer Betrag und eine leere Zahl in einem besuchten Schritt
    /// sind nicht offen; sie heissen wie bisher «keine Angabe».
    /// </summary>
    public bool IsOpen(VisibleCard card, FlowQuestion question)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(question);
        return !IsVisited(QuestionnaireStep.KeyOf(card, question))
            || Problem(card, question, withDrafts: false) is not null
            || NeedsDefault(card, question);
    }

    /// <summary>Schlüssel einer Frage für einen Bezug, z. B. <c>nettolohn@person:1</c>, für Eingaben und Hinweise.</summary>
    public static string KeyOf(FlowQuestion question, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(question);
        return $"{question.Question.Id}@{scope}";
    }

    /// <summary>Die Antwort, wie die Person sie gegeben hat, auch wenn sie zurzeit nicht im Profil für die Regeln steht.</summary>
    public FieldValue Value(FlowQuestion question, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(question);
        return question.Target.Kind == FieldKind.List
            ? FieldValue.Number(AnswerModel.Items(state.Answers, question.Target.ItemKind!.Value).Count)
            : ProfileEdits.Get(state.Answers, scope, question.Target, FlowYear.TaxYear);
    }

    /// <summary>Text im Eingabefeld: die Eingabe, solange sie nicht gültig ist, sonst die Antwort in fester Schreibweise.</summary>
    public string Text(FlowQuestion question, Scope scope)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (drafts.TryGetValue(KeyOf(question, scope), out var draft))
        {
            return draft;
        }

        return StoredText(question, scope);
    }

    /// <summary>
    /// Die Antwort als Text, ohne Eingabe. Eine leere Liste zeigt 0 erst, wenn die Person ihren Schritt mit «Weiter»
    /// verlassen hat; vorher fehlt die Antwort.
    /// </summary>
    private string StoredText(FlowQuestion question, Scope scope)
    {
        var value = Value(question, scope);
        if (question.Target.Kind == FieldKind.List)
        {
            return value.AsNumber() > 0 || IsVisited($"{question.Question.Card}@{scope}#{question.Question.Id}") ? NumberText.Format(value.AsNumber()) : string.Empty;
        }

        return value.State == AnswerState.Answered ? NumberText.Format(value.AsNumber(), question.Target.Kind) : string.Empty;
    }

    public AnswerProblem? ProblemOf(FlowQuestion question, Scope scope) =>
        problems.TryGetValue(KeyOf(question, scope), out var problem) ? problem : null;

    /// <summary>Setzt eine Antwort (nicht für Listen) und berechnet die sichtbaren Karten und Schritte neu.</summary>
    public async Task SetAsync(FlowQuestion question, Scope scope, FieldValue value)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (question.Target.Kind == FieldKind.List)
        {
            throw new ArgumentException("Die Zahl der Einträge setzt SetTextAsync.", nameof(question));
        }

        var key = KeyOf(question, scope);
        drafts.Remove(key);
        problems.Remove(key);
        state.SetAnswers(ProfileEdits.Set(state.Answers, scope, question.Target, value));
        await ChangedAsync();
    }

    /// <summary>
    /// Übernimmt die Eingabe eines Textfelds: leer heisst «nicht gefragt», eine gültige Zahl die Antwort; eine ungültige
    /// Eingabe bleibt stehen, bis die Person sie korrigiert, und «Weiter» meldet sie. Bei der Zahl der Kinder oder der
    /// unterstützten Personen kürzt oder verlängert die Antwort die Liste. Eine Meldung bleibt bis zum nächsten «Weiter»:
    /// Das Feld gibt seine Eingabe erst beim Verlassen weiter, also während des Klicks auf «Weiter»; verschwände die
    /// Meldung dann, rutschte der Knopf unter dem Zeiger weg, und der Klick ginge verloren (Task 6.4c).
    /// </summary>
    public async Task SetTextAsync(FlowQuestion question, Scope scope, string? text)
    {
        ArgumentNullException.ThrowIfNull(question);
        var key = KeyOf(question, scope);
        text = text?.Trim() ?? string.Empty;

        if (question.Target.Kind == FieldKind.List)
        {
            var kind = question.Target.ItemKind!.Value;
            var reading = text.Length == 0 ? default : NumberText.ReadCount(text, question.Target.MaxItems ?? MaxEntries);
            drafts[key] = reading.Value is { } count ? NumberText.Format(count) : text;
            if (reading.Value is { } entries)
            {
                state.SetAnswers(ProfileEdits.Resize(state.Answers, kind, (int)entries));
            }

            await ChangedAsync();
            return;
        }

        if (text.Length == 0)
        {
            drafts.Remove(key);
            state.SetAnswers(ProfileEdits.Set(state.Answers, scope, question.Target, FieldValue.NotAsked));
        }
        else if (Read(question, text) is { IsValid: true, Value: { } value })
        {
            drafts.Remove(key);
            state.SetAnswers(ProfileEdits.Set(state.Answers, scope, question.Target, FieldValue.Number(value)));
        }
        else
        {
            drafts[key] = text;
        }

        await ChangedAsync();
    }

    /// <summary>
    /// Kreuzt eine Antwort einer Mehrfachauswahl an oder weg. «Weiss nicht» schliesst die übrigen Antworten aus; ohne
    /// Kreuz ist die Frage «nicht gefragt», bis «Weiter» daraus «nichts davon» macht.
    /// </summary>
    public Task ToggleAsync(FlowQuestion question, Scope scope, string? option, bool selected)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (option is null)
        {
            return SetAsync(question, scope, selected ? FieldValue.Unknown : FieldValue.NotAsked);
        }

        var current = Value(question, scope);
        var names = current.State == AnswerState.Answered ? current.AsMultiChoice().ToHashSet(StringComparer.Ordinal) : [];
        if (selected)
        {
            names.Add(option);
        }
        else
        {
            names.Remove(option);
        }

        var ordered = question.Target.Values.Where(names.Contains).ToList();
        return SetAsync(question, scope, ordered.Count == 0 ? FieldValue.NotAsked : FieldValue.MultiChoice(ordered));
    }

    public async Task ChooseYearAsync(int taxYear)
    {
        if (Catalogs.Find(taxYear) is null)
        {
            throw new ArgumentOutOfRangeException(nameof(taxYear), taxYear, "Dieses Steuerjahr wird nicht angeboten.");
        }

        problems.Clear();
        state.SetTaxYear(taxYear);
        await ChangedAsync();
    }

    /// <summary>
    /// «Weiter»: prüft die Frage des Schritts und geht zum nächsten Schritt, zum Ende oder zur Übersicht. Bei Hinweisen
    /// bleibt der Schritt stehen; die Methode gibt dann <c>false</c> zurück.
    /// </summary>
    public Task<bool> ContinueAsync() => LeaveAsync(toOverview: false);

    /// <summary>
    /// «Zur Auswertung»: prüft den Schritt wie «Weiter» und springt zur Übersicht mit der Auswertung, sobald die Karten für
    /// den Haushalt abgeschlossen sind oder danach alles abgeschlossen ist (<see cref="CanGoToOverview"/>).
    /// </summary>
    public Task<bool> ToOverviewAsync() => LeaveAsync(toOverview: true);

    /// <summary>
    /// «Zurück»: zum vorherigen Schritt; vom Ende zum letzten Schritt, von der Übersicht zum letzten besuchten Schritt (Plan
    /// 002, Entscheidungsprotokoll vom 2026-12-21). Ohne Prüfung.
    /// </summary>
    public async Task BackAsync()
    {
        if (!CanGoBack)
        {
            return;
        }

        problems.Clear();
        Current = Current.Kind switch
        {
            StepKind.Exit => Steps[^1],
            StepKind.Overview => Steps.LastOrDefault(step => step.Kind == StepKind.TaxYear ? Year is not null : IsVisited(step.Key)) ?? Steps[^1],
            _ => Steps[IndexOf(Current.Key) - 1],
        };
        await SaveAsync();
    }

    /// <summary>«Fragebogen fortsetzen» in der Auswertung: zum ersten Schritt, der nicht abgeschlossen ist (Spec 002, AK-4.4).</summary>
    public async Task ResumeAsync()
    {
        problems.Clear();
        Current = Steps.FirstOrDefault(step => !IsComplete(step)) ?? Current;
        await SaveAsync();
    }

    /// <summary>
    /// «Beantworten» bei einer offenen Frage: zu ihrem Schritt, wenn der Fragebogen ihn zeigt, sonst zum ersten offenen
    /// Schritt ihrer Karte, sonst zum ersten offenen Schritt des Fragebogens (Plan 002, Entscheidungsprotokoll vom
    /// 2026-12-21). Mit dem Schlüssel einer Karte, wie «Beantworten» in «Deine Antworten», zum ersten offenen Schritt der
    /// Karte. Offen heisst nicht abgeschlossen.
    /// </summary>
    public async Task AnswerAsync(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        problems.Clear();
        var cardKey = QuestionnaireStep.CardKeyOf(key);
        Current = Steps.FirstOrDefault(step => step.Key == key)
            ?? Steps.FirstOrDefault(step => step.Card is { } card && QuestionnaireStep.CardKey(card) == cardKey && !IsComplete(step))
            ?? Steps.FirstOrDefault(step => !IsComplete(step))
            ?? Current;
        await SaveAsync();
    }

    /// <summary>
    /// Springt zu einer Stelle, z. B. mit «Steuerjahr ändern» oder mit «Ändern» in der Auswertung zum Schritt einer Frage.
    /// Mit dem Schlüssel einer Karte, wie «Ändern» in «Deine Antworten», zur ersten Frage der Karte.
    /// </summary>
    public async Task GoToAsync(string key)
    {
        problems.Clear();
        Current = Steps.FirstOrDefault(step => step.Key == key)
            ?? Steps.FirstOrDefault(step => step.Card is { } card && QuestionnaireStep.CardKey(card) == key)
            ?? Current;
        await SaveAsync();
    }

    /// <summary>Ist der Schritt abgeschlossen: besucht, mit allen nötigen Antworten und ohne offenes Thema?</summary>
    public bool IsComplete(QuestionnaireStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Kind switch
        {
            StepKind.TaxYear => Year is not null,
            StepKind.Question => IsVisited(step.Key)
                && Check(step.Step!, withDrafts: false).Count == 0
                && !step.Step!.Questions.Any(question => NeedsDefault(step.Step.Card, question)),
            _ => true,
        };
    }

    private const int MaxEntries = 20;

    /// <summary>
    /// Hat die Person den Schritt mit «Weiter» verlassen? Ein Schlüssel einer Karte ohne Frage, wie ihn Stände von vor
    /// US-4 haben, gilt für alle Schritte der Karte (Spec 002, AK-4.6).
    /// </summary>
    private bool IsVisited(string key) =>
        state.Visited.Contains(key) || state.Visited.Contains(QuestionnaireStep.CardKeyOf(key));

    private async Task<bool> LeaveAsync(bool toOverview)
    {
        problems.Clear();
        if (Current.Kind == StepKind.TaxYear)
        {
            if (Year is null)
            {
                problems[QuestionnaireStep.TaxYearKey] = new AnswerProblem(ProblemKind.Choose);
                return false;
            }
        }
        else if (Current.Kind == StepKind.Question)
        {
            var step = Current.Step!;
            foreach (var (key, problem) in Check(step, withDrafts: true))
            {
                problems[key] = problem;
            }

            if (problems.Count > 0)
            {
                return false;
            }

            var answers = state.Answers;
            foreach (var question in step.Questions)
            {
                if (CardSteps.DefaultOf(step.Card.Card, question, Value(question, step.Card.Scope)) is { } value)
                {
                    answers = ProfileEdits.Set(answers, step.Card.Scope, question.Target, value);
                }
            }

            state.SetAnswers(answers);
            state.MarkVisited(Current.Key);
            foreach (var question in step.Questions.Where(question => question.Target.Kind == FieldKind.List))
            {
                drafts.Remove(KeyOf(question, step.Card.Scope));
            }

            Recompute();
        }
        else
        {
            return false;
        }

        // Enden prüft der Fragebogen nach dem letzten Schritt einer Karte: Der Durchgang hört mit der Karte auf, deren Ende
        // gilt, also kommt nach ihrem letzten Schritt das Ende.
        var index = IndexOf(Current.Key);
        Current = toOverview && Walk.Exit is null && (HouseholdComplete || Steps.Skip(index + 1).All(IsComplete)) ? QuestionnaireStep.Overview
            : index + 1 < Steps.Count ? Steps[index + 1]
            : Walk.Exit is null ? QuestionnaireStep.Overview
            : QuestionnaireStep.Exit;
        await SaveAsync(left: true);
        return true;
    }

    /// <summary>
    /// Hat jede Frage des Schritts eine gültige Antwort? Wie bei den offenen Fragen (Plan 002, Abschnitt 8) ist auch ein
    /// Betrag ohne Antwort offen, ein Thema ohne Kreuz ebenso.
    /// </summary>
    private bool IsAnswered(CardStep step) =>
        Check(step, withDrafts: false).Count == 0
        && step.Questions.All(question => question.Target.Kind == FieldKind.List
            ? StoredText(question, step.Card.Scope).Length > 0
            : Value(question, step.Card.Scope).State != AnswerState.NotAsked);

    /// <summary>Braucht die Frage beim Verlassen ihres Schritts eine Vorgabe, weil sie ohne Antwort ist?</summary>
    private bool NeedsDefault(VisibleCard card, FlowQuestion question) =>
        CardSteps.DefaultOf(card.Card, question, Value(question, card.Scope)) is not null;

    /// <summary>Hinweise zu den Fragen eines Schritts: fehlende Antworten und, mit Eingaben, ungültige Zahlen.</summary>
    private List<(string Key, AnswerProblem Problem)> Check(CardStep step, bool withDrafts)
    {
        var found = new List<(string, AnswerProblem)>();
        foreach (var question in step.Questions)
        {
            if (Problem(step.Card, question, withDrafts) is { } problem)
            {
                found.Add((KeyOf(question, step.Card.Scope), problem));
            }
        }

        return found;
    }

    /// <summary>Der Hinweis zu einer Frage: eine fehlende Antwort oder, mit Eingaben, eine ungültige Zahl; sonst <c>null</c>.</summary>
    private AnswerProblem? Problem(VisibleCard card, FlowQuestion question, bool withDrafts)
    {
        var key = KeyOf(question, card.Scope);
        if (withDrafts && drafts.TryGetValue(key, out var draft) && DraftProblem(question, draft) is { } invalid)
        {
            return invalid;
        }

        var value = Value(question, card.Scope);
        ProblemKind? missing = question.Target.Kind switch
        {
            FieldKind.YesNo when CardSteps.IsTopic(card.Card, question) => null,
            FieldKind.YesNo or FieldKind.Choice when value.State == AnswerState.NotAsked => ProblemKind.Choose,

            // Zwei Fragen können dasselbe Feld setzen, z. B. die Wohnsituation mit und ohne Ehe; eine Antwort, die diese
            // Frage nicht anbietet, muss die Person neu wählen.
            FieldKind.Choice when value.State == AnswerState.Answered && !Offers(question, value.AsChoice()) => ProblemKind.Choose,
            FieldKind.MultiChoice when question.Target.MinValues > 0
                && (value.State == AnswerState.NotAsked || (value.State == AnswerState.Answered && value.AsMultiChoice().Count < question.Target.MinValues))
                => ProblemKind.ChooseAtLeastOne,
            FieldKind.Year when value.State == AnswerState.NotAsked => ProblemKind.YearRequired,
            FieldKind.List when (withDrafts && drafts.TryGetValue(key, out var count) ? count : StoredText(question, card.Scope)).Length == 0
                => ProblemKind.CountRequired,
            _ => null,
        };
        return missing is { } kind ? new AnswerProblem(kind) : null;
    }

    private static bool Offers(FlowQuestion question, string option) =>
        question.Question.Options?.Any(candidate => candidate.Value == option) ?? question.Target.Values.Contains(option, StringComparer.Ordinal);

    private AnswerProblem? DraftProblem(FlowQuestion question, string draft)
    {
        if (draft.Length == 0)
        {
            return question.Target.Kind == FieldKind.List ? new AnswerProblem(ProblemKind.CountRequired) : null;
        }

        var reading = question.Target.Kind == FieldKind.List
            ? NumberText.ReadCount(draft, question.Target.MaxItems ?? MaxEntries)
            : Read(question, draft);
        return reading.IsValid ? null : new AnswerProblem(Map(reading.Problem), reading.Minimum, reading.Maximum);
    }

    private static NumberReading Read(FlowQuestion question, string text) =>
        NumberText.Read(text, question.Target, question.Question.Input?.Min, question.Question.Input?.Max);

    private static ProblemKind Map(NumberProblem problem) => problem switch
    {
        NumberProblem.Amount => ProblemKind.Amount,
        NumberProblem.Integer => ProblemKind.Integer,
        NumberProblem.YearFormat => ProblemKind.YearFormat,
        NumberProblem.Range => ProblemKind.Range,
        NumberProblem.Minimum => ProblemKind.Minimum,
        NumberProblem.Maximum => ProblemKind.Maximum,
        _ => ProblemKind.Number,
    };

    private async Task ChangedAsync()
    {
        Recompute();
        if (Current.Kind == StepKind.Question && IndexOf(Current.Key) < 0)
        {
            Current = Resolve(null);
        }

        await SaveAsync();
    }

    /// <summary>
    /// Speichert die Stelle. Nach einem erfolgreichen «Weiter» (<paramref name="left"/>) und beim ersten Erreichen der
    /// Übersicht oder des Endes merkt sich der Zustand zuerst die Nachricht für die Nutzungszahlen, dann schickt der Client
    /// sie: So zählen ein Reload, «Zurück» und «Steuerjahr ändern» nichts doppelt (Plan 001, Entscheidungsprotokoll vom
    /// 2026-12-15, Task 5.3). Ein Reload erreicht die Stelle nicht neu; er geht nicht über diese Methode.
    /// </summary>
    private async Task SaveAsync(bool left = false)
    {
        List<string> events = [];
        if (left && state.MarkReported(UsageEvents.Started))
        {
            events.Add(UsageEvents.Started);
        }

        if (Current.Kind is StepKind.Exit or StepKind.Overview && state.MarkReported(UsageEvents.Completed))
        {
            events.Add(UsageEvents.Completed);
        }

        state.SetPosition(Current.Key);
        await state.SaveAsync();
        foreach (var usageEvent in events)
        {
            report(usageEvent);
        }
    }

    private void Recompute()
    {
        Walk = FlowYear.Flow.Walk(state.Answers, FlowYear.Parameters);
        Steps =
        [
            .. OffersYearChoice ? [QuestionnaireStep.TaxYear] : Array.Empty<QuestionnaireStep>(),
            .. Walk.Cards.SelectMany(CardSteps.Of).Select(step => new QuestionnaireStep(StepKind.Question, step)),
        ];
        if (Current is { Kind: StepKind.Question } current && Steps.FirstOrDefault(step => step.Key == current.Key) is { } updated)
        {
            Current = updated;
        }
    }

    private int IndexOf(string key)
    {
        for (var index = 0; index < Steps.Count; index++)
        {
            if (Steps[index].Key == key)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Die Stelle zu einem gespeicherten Schlüssel. Der Schlüssel einer Karte, wie ihn Stände von vor US-4 haben, öffnet
    /// ihre erste Frage ohne Antwort; die beantworteten Fragen davor gelten dann als besucht, denn vor US-4 standen sie auf
    /// derselben Seite. Hat jede Frage der Karte eine Antwort, öffnet er ihre erste (Spec 002, AK-4.6; Plan 002,
    /// Entscheidungsprotokoll vom 2026-12-21). Gibt es die Stelle nicht mehr, der erste Schritt, der nicht abgeschlossen
    /// ist, sonst das Ende oder die Übersicht. Die Übersicht bleibt auch mit offenen Fragen, sobald die Karten für den
    /// Haushalt abgeschlossen sind (Spec 002, AK-4.4). Ohne gewähltes Steuerjahr immer die Karte zum Steuerjahr.
    /// </summary>
    private QuestionnaireStep Resolve(string? key)
    {
        if (Year is null)
        {
            return QuestionnaireStep.TaxYear;
        }

        var allComplete = Steps.All(IsComplete);
        switch (key)
        {
            case QuestionnaireStep.ExitKey when Walk.Exit is not null && allComplete:
                return QuestionnaireStep.Exit;
            case QuestionnaireStep.OverviewKey when Walk.Exit is null && (allComplete || HouseholdComplete):
                return QuestionnaireStep.Overview;
        }

        if (Steps.FirstOrDefault(step => step.Key == key) is { } stored)
        {
            return stored;
        }

        var ofCard = Steps.Where(step => step.Card is { } card && QuestionnaireStep.CardKey(card) == key).ToList();
        if (ofCard.Count > 0)
        {
            var open = ofCard.FindIndex(step => !IsAnswered(step.Step!));
            if (open < 0)
            {
                return ofCard[0];
            }

            foreach (var answered in ofCard.Take(open))
            {
                state.MarkVisited(answered.Key);
            }

            return ofCard[open];
        }

        return Steps.FirstOrDefault(step => !IsComplete(step))
            ?? (Walk.Exit is null ? QuestionnaireStep.Overview : QuestionnaireStep.Exit);
    }
}
