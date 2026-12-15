using TaxBear.Domain;
using TaxBear.Domain.Answers;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Questionnaire;
using TaxBear.Domain.Rules;
using TaxBear.Domain.Statistics;
using TaxBear.Web.Client.Catalogs;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Client.Questionnaire;

/// <summary>Art einer Stelle im Fragebogen: Karte zum Steuerjahr, Fragekarte, Ende oder Übersicht.</summary>
public enum StepKind
{
    TaxYear,
    Card,
    Exit,
    Overview,
}

/// <summary>Eine Stelle im Fragebogen; bei einer Fragekarte mit den sichtbaren Fragen für ihren Bezug.</summary>
public sealed record QuestionnaireStep(StepKind Kind, VisibleCard? Card = null)
{
    public const string TaxYearKey = "steuerjahr";
    public const string ExitKey = "ende";
    public const string OverviewKey = "uebersicht";

    public static QuestionnaireStep TaxYear { get; } = new(StepKind.TaxYear);

    public static QuestionnaireStep Exit { get; } = new(StepKind.Exit);

    public static QuestionnaireStep Overview { get; } = new(StepKind.Overview);

    /// <summary>Schlüssel der Stelle, z. B. <c>erwerb@person:1</c>; so steht sie im sessionStorage.</summary>
    public string Key => Kind switch
    {
        StepKind.TaxYear => TaxYearKey,
        StepKind.Exit => ExitKey,
        StepKind.Overview => OverviewKey,
        _ => CardKey(Card!),
    };

    public static string CardKey(VisibleCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return $"{card.Card.Card.Id}@{card.Scope}";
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

/// <summary>
/// Ablauf des Fragebogens im Client (Task 3.2): Er verbindet die geladenen Kataloge mit dem Zustand im sessionStorage.
/// Die Karten kommen aus <see cref="QuestionFlow.Walk"/>; davor steht die Karte zum Steuerjahr, wenn der Server mehrere
/// Steuerjahre anbietet. «Weiter» prüft die Antworten der Karte (Entscheidungsprotokoll vom 2026-12-14): Ja/Nein, Auswahl,
/// Jahr und Anzahl brauchen eine Antwort, Beträge und Zahlen nicht; nicht angekreuzte Themen heissen «Nein», eine
/// Mehrfachauswahl ohne Kreuz «nichts davon».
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
    /// Schickt eine Nachricht für die Nutzungszahlen (Task 5.3, AK-8.3): «started» nach dem ersten erfolgreichen «Weiter»,
    /// «completed», wenn die Person zum ersten Mal die Übersicht oder das Ende erreicht; je Fragebogen höchstens einmal.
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

    /// <summary>Karte zum Steuerjahr, falls es eine gibt, und die sichtbaren Fragekarten; ohne Ende und Übersicht.</summary>
    public IReadOnlyList<QuestionnaireStep> Steps { get; private set; } = [];

    public QuestionnaireStep Current { get; private set; }

    /// <summary>Nummer der aktuellen Karte für «Karte n von m»; <c>null</c> beim Ende und bei der Übersicht.</summary>
    public int? Number => Current.Kind is StepKind.TaxYear or StepKind.Card ? IndexOf(Current.Key) + 1 : null;

    public int Total => Steps.Count;

    /// <summary>Hinweise zur aktuellen Karte nach «Weiter»; leer, solange alles stimmt.</summary>
    public IReadOnlyDictionary<string, AnswerProblem> Problems => problems;

    public bool CanGoBack => Current.Kind switch
    {
        StepKind.Exit or StepKind.Overview => Steps.Count > 0,
        _ => IndexOf(Current.Key) > 0,
    };

    /// <summary>
    /// «Zur Auswertung» gibt es auf einer Karte, wenn danach alle Karten abgeschlossen sind und der Fragebogen nicht endet:
    /// besucht, mit allen nötigen Antworten.
    /// </summary>
    public bool CanGoToOverview =>
        Current.Kind is StepKind.TaxYear or StepKind.Card
        && Year is not null
        && Walk.Exit is null
        && Steps.Skip(IndexOf(Current.Key) + 1).All(IsComplete);

    /// <summary>Personen bekommen nur bei Ehepaaren eine Nummer; Kinder und unterstützte Personen immer.</summary>
    public bool LabelsPersons => QuestionFlow.PersonCount(Walk.Profile) > 1;

    /// <summary>
    /// Die Auswertung mit dem Profil des Fragebogens, gerechnet im Browser ohne Requests (Entscheidungsprotokoll vom
    /// 2026-12-14, Task 4.1). Sie nutzt den Katalog, mit dem der Fragebogen läuft; dessen Abzüge liest sie beim ersten Mal
    /// aus der Antwort des Servers (Entscheidungsprotokoll vom 2026-12-15, Task 5.4b).
    /// </summary>
    /// <exception cref="CatalogLoadException">Die Abzüge des Steuerjahrs lassen sich nicht lesen.</exception>
    public TaxEvaluation Evaluate()
    {
        var (catalog, parameters) = FlowYear.ForEvaluation();
        return EvaluationBuilder.Build(catalog, parameters, Walk, RuleRegistry.All, UiText.Of);
    }

    /// <summary>Schlüssel einer Frage für einen Bezug, z. B. <c>erwerb@person:1</c>.</summary>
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
    /// Die Antwort als Text, ohne Eingabe. Eine leere Liste zeigt 0 erst, wenn die Person ihre Karte abgeschlossen hat;
    /// vorher fehlt die Antwort.
    /// </summary>
    private string StoredText(FlowQuestion question, Scope scope)
    {
        var value = Value(question, scope);
        if (question.Target.Kind == FieldKind.List)
        {
            return value.AsNumber() > 0 || state.Visited.Contains($"{question.Question.Card}@{scope}") ? NumberText.Format(value.AsNumber()) : string.Empty;
        }

        return value.State == AnswerState.Answered ? NumberText.Format(value.AsNumber(), question.Target.Kind) : string.Empty;
    }

    public AnswerProblem? ProblemOf(FlowQuestion question, Scope scope) =>
        problems.TryGetValue(KeyOf(question, scope), out var problem) ? problem : null;

    /// <summary>Ist die Frage ein Thema ihrer Karte, also ein Kästchen der Themenwahl?</summary>
    public static bool IsTopic(VisibleCard card, FlowQuestion question)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Card.Topics.Any(topic => topic.Question == question);
    }

    /// <summary>Setzt eine Antwort (nicht für Listen) und berechnet die sichtbaren Karten neu.</summary>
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
    /// unterstützten Personen kürzt oder verlängert die Antwort die Liste.
    /// </summary>
    public async Task SetTextAsync(FlowQuestion question, Scope scope, string? text)
    {
        ArgumentNullException.ThrowIfNull(question);
        var key = KeyOf(question, scope);
        text = text?.Trim() ?? string.Empty;
        problems.Remove(key);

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
    /// «Weiter»: prüft die Antworten der Karte und geht zur nächsten Karte, zum Ende oder zur Übersicht. Bei Hinweisen
    /// bleibt die Karte stehen; die Methode gibt dann <c>false</c> zurück.
    /// </summary>
    public Task<bool> ContinueAsync() => LeaveAsync(toOverview: false);

    /// <summary>«Zur Auswertung»: prüft die Karte wie «Weiter» und springt zur Übersicht mit der Auswertung, wenn danach alles abgeschlossen ist.</summary>
    public Task<bool> ToOverviewAsync() => LeaveAsync(toOverview: true);

    /// <summary>«Zurück»: zur vorherigen Karte; vom Ende und von der Übersicht zur letzten Karte. Ohne Prüfung.</summary>
    public async Task BackAsync()
    {
        if (!CanGoBack)
        {
            return;
        }

        problems.Clear();
        Current = Current.Kind is StepKind.Exit or StepKind.Overview ? Steps[^1] : Steps[IndexOf(Current.Key) - 1];
        await SaveAsync();
    }

    /// <summary>Springt zu einer Karte, z. B. mit «Ändern» in der Übersicht oder mit «Steuerjahr ändern».</summary>
    public async Task GoToAsync(string key)
    {
        problems.Clear();
        Current = Steps.FirstOrDefault(step => step.Key == key) ?? Current;
        await SaveAsync();
    }

    /// <summary>Ist die Karte abgeschlossen: besucht, mit allen nötigen Antworten und ohne offenes Thema?</summary>
    public bool IsComplete(QuestionnaireStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Kind switch
        {
            StepKind.TaxYear => Year is not null,
            StepKind.Card => state.Visited.Contains(step.Key)
                && Check(step.Card!, withDrafts: false).Count == 0
                && !step.Card!.Questions.Any(question => NeedsDefault(step.Card, question)),
            _ => true,
        };
    }

    private const int MaxEntries = 20;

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
        else if (Current.Kind == StepKind.Card)
        {
            var card = Current.Card!;
            foreach (var (key, problem) in Check(card, withDrafts: true))
            {
                problems[key] = problem;
            }

            if (problems.Count > 0)
            {
                return false;
            }

            var answers = state.Answers;
            foreach (var question in card.Questions.Where(question => NeedsDefault(card, question)))
            {
                var value = question.Target.Kind == FieldKind.YesNo ? FieldValue.YesNo(false) : FieldValue.MultiChoice([]);
                answers = ProfileEdits.Set(answers, card.Scope, question.Target, value);
            }

            state.SetAnswers(answers);
            state.MarkVisited(Current.Key);
            foreach (var question in card.Questions.Where(question => question.Target.Kind == FieldKind.List))
            {
                drafts.Remove(KeyOf(question, card.Scope));
            }

            Recompute();
        }
        else
        {
            return false;
        }

        var index = IndexOf(Current.Key);
        var endsHere = Walk.Exit is not null && Current.Kind == StepKind.Card && Walk.Cards.Count > 0
            && QuestionnaireStep.CardKey(Walk.Cards[^1]) == Current.Key;
        Current = endsHere ? QuestionnaireStep.Exit
            : toOverview && Walk.Exit is null && Steps.Skip(index + 1).All(IsComplete) ? QuestionnaireStep.Overview
            : index + 1 < Steps.Count ? Steps[index + 1]
            : Walk.Exit is null ? QuestionnaireStep.Overview
            : QuestionnaireStep.Exit;
        await SaveAsync(left: true);
        return true;
    }

    /// <summary>Nicht angekreuzte Themen werden «Nein», eine Mehrfachauswahl ohne Kreuz «nichts davon».</summary>
    private bool NeedsDefault(VisibleCard card, FlowQuestion question)
    {
        var value = Value(question, card.Scope);
        return value.State == AnswerState.NotAsked
            && ((question.Target.Kind == FieldKind.YesNo && IsTopic(card, question))
                || (question.Target.Kind == FieldKind.MultiChoice && question.Target.MinValues == 0));
    }

    /// <summary>Hinweise zu den sichtbaren Fragen einer Karte: fehlende Antworten und, mit Eingaben, ungültige Zahlen.</summary>
    private List<(string Key, AnswerProblem Problem)> Check(VisibleCard card, bool withDrafts)
    {
        var found = new List<(string, AnswerProblem)>();
        foreach (var question in card.Questions)
        {
            var key = KeyOf(question, card.Scope);
            if (withDrafts && drafts.TryGetValue(key, out var draft) && DraftProblem(question, draft) is { } invalid)
            {
                found.Add((key, invalid));
                continue;
            }

            var value = Value(question, card.Scope);
            ProblemKind? missing = question.Target.Kind switch
            {
                FieldKind.YesNo when IsTopic(card, question) => null,
                FieldKind.YesNo or FieldKind.Choice when value.State == AnswerState.NotAsked => ProblemKind.Choose,

                // Zwei Fragen können dasselbe Feld setzen, z. B. die Wohnsituation mit und ohne Ehe; eine Antwort, die
                // diese Frage nicht anbietet, muss die Person neu wählen.
                FieldKind.Choice when value.State == AnswerState.Answered && !Offers(question, value.AsChoice()) => ProblemKind.Choose,
                FieldKind.MultiChoice when question.Target.MinValues > 0
                    && (value.State == AnswerState.NotAsked || (value.State == AnswerState.Answered && value.AsMultiChoice().Count < question.Target.MinValues))
                    => ProblemKind.ChooseAtLeastOne,
                FieldKind.Year when value.State == AnswerState.NotAsked => ProblemKind.YearRequired,
                FieldKind.List when (withDrafts && drafts.TryGetValue(key, out var count) ? count : StoredText(question, card.Scope)).Length == 0
                    => ProblemKind.CountRequired,
                _ => null,
            };
            if (missing is { } kind)
            {
                found.Add((key, new AnswerProblem(kind)));
            }
        }

        return found;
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
        if (Current.Kind == StepKind.Card && IndexOf(Current.Key) < 0)
        {
            Current = Resolve(null);
        }

        await SaveAsync();
    }

    /// <summary>
    /// Speichert die Stelle. Nach einem erfolgreichen «Weiter» (<paramref name="left"/>) und beim ersten Erreichen der
    /// Übersicht oder des Endes merkt sich der Zustand zuerst die Nachricht für die Nutzungszahlen, dann schickt der Client
    /// sie: So zählen ein Reload, «Zurück» und «Steuerjahr ändern» nichts doppelt (Entscheidungsprotokoll vom 2026-12-15,
    /// Task 5.3). Ein Reload erreicht die Stelle nicht neu; er geht nicht über diese Methode.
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
        Steps = [.. OffersYearChoice ? [QuestionnaireStep.TaxYear] : Array.Empty<QuestionnaireStep>(), .. Walk.Cards.Select(card => new QuestionnaireStep(StepKind.Card, card))];
        if (Current is { Kind: StepKind.Card } current && Steps.FirstOrDefault(step => step.Key == current.Key) is { } updated)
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
    /// Die Stelle zu einem gespeicherten Schlüssel; gibt es sie nicht mehr, die erste Karte, die nicht abgeschlossen ist,
    /// sonst das Ende oder die Übersicht. Ohne gewähltes Steuerjahr immer die Karte zum Steuerjahr.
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
            case QuestionnaireStep.OverviewKey when Walk.Exit is null && allComplete:
                return QuestionnaireStep.Overview;
        }

        if (Steps.FirstOrDefault(step => step.Key == key) is { } stored)
        {
            return stored;
        }

        return Steps.FirstOrDefault(step => !IsComplete(step))
            ?? (Walk.Exit is null ? QuestionnaireStep.Overview : QuestionnaireStep.Exit);
    }
}
