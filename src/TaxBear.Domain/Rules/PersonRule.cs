using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Regel für einen Abzug je steuerpflichtige Person (plan.md, Abschnitt 3, «Regeln»): eine Zeile je Person, Steuerhoheit
/// und Steuerart, bei der es den Abzug gibt, sonst eine Zeile «gibt es nicht». Fehlt der Abzug im Katalog des Steuerjahrs,
/// liefert die Regel nichts (Entscheidungsprotokoll vom 2026-12-11). Tipps fürs nächste Jahr gibt es je Person, wenn die
/// Regel sie bei allen Steuerhoheiten nennt, bei denen der Abzug angeboten ist (Entscheidungsprotokoll vom 2026-12-14,
/// Task 4.1b).
/// </summary>
internal abstract class PersonRule : IDeductionRule
{
    public abstract string Id { get; }

    public abstract IReadOnlyCollection<string> InputFields { get; }

    public abstract IReadOnlyCollection<ParameterRef> Parameters { get; }

    public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(parameters);

        if (parameters.Offer(Id) is not { } offer)
        {
            return new RuleEvaluation(Id, [], []);
        }

        var lines = new List<ResultLine>();
        foreach (var jurisdiction in parameters.Jurisdictions)
        {
            if (!offer.Jurisdictions.TryGetValue(jurisdiction, out var offered))
            {
                lines.Add(RuleLines.NotOffered(jurisdiction, parameters));
                continue;
            }

            var persons = profile.Persons
                .Select((person, index) => new PersonContext(profile, person, Scope.Person(index + 1), jurisdiction, parameters))
                .ToList();
            var drafts = Adjust(persons, [.. persons.Select(Evaluate)]);
            for (var index = 0; index < persons.Count; index++)
            {
                lines.AddRange(offered.TaxKinds.Select(taxKind => persons[index].ToLine(drafts[index], taxKind)));
            }
        }

        return new RuleEvaluation(Id, lines, Tips(profile, parameters, offer));
    }

    /// <summary>Die Zeile einer Person bei der Steuerhoheit von <paramref name="person"/>.</summary>
    protected abstract LineDraft Evaluate(PersonContext person);

    /// <summary>Schlüssel der Tipps einer Person bei der Steuerhoheit von <paramref name="person"/>; ohne Tipps, wenn nicht überschrieben.</summary>
    protected virtual IEnumerable<string> Tips(PersonContext person) => [];

    /// <summary>Für Bedingungen, die von beiden Personen abhängen, z. B. bei Ehepaaren; ohne Änderung, wenn nicht überschrieben.</summary>
    protected virtual IReadOnlyList<LineDraft> Adjust(IReadOnlyList<PersonContext> persons, IReadOnlyList<LineDraft> drafts) => drafts;

    // Eigene Kontexte, damit die Tipps die Parameter der Zeilen nicht verändern.
    private List<Tip> Tips(TaxpayerProfile profile, TaxYearParameters parameters, DeductionOffer offer)
    {
        var offered = parameters.Jurisdictions.Where(offer.Jurisdictions.ContainsKey).ToList();
        var tips = new List<Tip>();
        for (var index = 0; offered.Count > 0 && index < profile.Persons.Count; index++)
        {
            var scope = Scope.Person(index + 1);
            var keys = offered
                .Select(jurisdiction => Tips(new PersonContext(profile, profile.Persons[index], scope, jurisdiction, parameters)).ToList())
                .Aggregate((common, next) => [.. common.Intersect(next, StringComparer.Ordinal)]);
            tips.AddRange(keys.Distinct(StringComparer.Ordinal).Select(key => new Tip(new MessageRef(key), scope)));
        }

        return tips;
    }
}

/// <summary>Eine Person bei einer Steuerhoheit; merkt sich die Parameter, die die Regel für die Zeile liest.</summary>
internal sealed class PersonContext(TaxpayerProfile profile, PersonAnswers person, Scope scope, JurisdictionId jurisdiction, TaxYearParameters parameters)
{
    private readonly List<ParameterRef> used = [];

    public TaxpayerProfile Profile => profile;

    public PersonAnswers Person => person;

    public Scope Scope => scope;

    public JurisdictionId Jurisdiction => jurisdiction;

    public TaxYearParameters Parameters => parameters;

    public int TaxYear => parameters.TaxYear;

    /// <summary>Kantons- und Gemeindesteuern Kanton Bern.</summary>
    public bool IsCanton => jurisdiction == JurisdictionId.Be;

    /// <summary>Direkte Bundessteuer.</summary>
    public bool IsFederal => jurisdiction == JurisdictionId.Ch;

    /// <summary>Die Parameter, die die Regel für die Person gelesen hat.</summary>
    public IReadOnlyList<ParameterRef> UsedParameters => used;

    /// <summary>Wert eines Parameters dieser Steuerhoheit oder <c>null</c>; die Zeile führt ihn unter den genutzten Parametern.</summary>
    public decimal? Number(string key)
    {
        var reference = new ParameterRef(jurisdiction, key);
        if (!used.Contains(reference))
        {
            used.Add(reference);
        }

        return parameters.Number(reference);
    }

    /// <summary>Zeile «nicht anwendbar» ohne Beträge und Parameter, sonst mit den Parametern, die die Regel gelesen hat.</summary>
    public ResultLine ToLine(LineDraft draft, TaxKind taxKind) => new(
        jurisdiction,
        taxKind,
        scope,
        draft.Status,
        draft.Limit,
        draft.Deductible,
        draft.Calculation,
        draft.OpenQuestions,
        draft.OpenAnswers,
        draft.Status == Applicability.NotApplicable ? [] : [.. used])
    {
        Notes = draft.Status == Applicability.NotApplicable ? [] : draft.Notes,
        Pending = draft.ShownPending,
    };
}
