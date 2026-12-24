using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Eine Zeile im Aufbau für Regeln je Haushalt und je Kind: Bezug, Steuerhoheit und Steuerart. Merkt sich die Parameter,
/// die die Regel für diese Zeile liest; Einkommen und Vermögen haben so je eigene Parameter (Entscheidungsprotokoll vom
/// 2026-12-12, Task 2.5).
/// </summary>
internal abstract class LineContext(TaxpayerProfile profile, Scope scope, JurisdictionId jurisdiction, TaxKind taxKind, TaxYearParameters parameters)
{
    private readonly List<ParameterRef> used = [];

    public TaxpayerProfile Profile => profile;

    public Scope Scope => scope;

    public JurisdictionId Jurisdiction => jurisdiction;

    public TaxKind TaxKind => taxKind;

    public TaxYearParameters Parameters => parameters;

    public int TaxYear => parameters.TaxYear;

    /// <summary>Kantons- und Gemeindesteuern Kanton Bern.</summary>
    public bool IsCanton => jurisdiction == JurisdictionId.Be;

    /// <summary>Direkte Bundessteuer.</summary>
    public bool IsFederal => jurisdiction == JurisdictionId.Ch;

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

    /// <summary>
    /// Nennt der Abzug im Katalog des Steuerjahrs den Parameter? Daran erkennt eine Regel, welcher ihrer Teile gilt
    /// (<see cref="RuleVariant"/>).
    /// </summary>
    public bool Offers(string deductionId, ParameterRef parameter) => parameters.Offer(deductionId)?.Names(parameter) == true;

    /// <summary>
    /// Führt auch die Parameter, die eine andere Zeile im Aufbau gelesen hat, z. B. die Prüfung eines Kindes für eine Zeile
    /// des Haushalts.
    /// </summary>
    public void Include(LineContext other) => Include(other.used);

    /// <summary>Führt auch die Parameter, die die Prüfung einer Person gelesen hat, z. B. ihre Säule 3a für den Haushalt.</summary>
    public void Include(PersonContext other) => Include(other.UsedParameters);

    private void Include(IEnumerable<ParameterRef> references)
    {
        foreach (var reference in references.Where(reference => !used.Contains(reference)).ToList())
        {
            used.Add(reference);
        }
    }

    /// <summary>Zeile «nicht anwendbar» ohne Beträge und Parameter, sonst mit den Parametern, die die Regel gelesen hat.</summary>
    public ResultLine ToLine(LineDraft draft) => new(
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

/// <summary>Der Haushalt bei einer Steuerhoheit und Steuerart.</summary>
internal sealed class HouseholdContext(TaxpayerProfile profile, JurisdictionId jurisdiction, TaxKind taxKind, TaxYearParameters parameters)
    : LineContext(profile, Scope.Household, jurisdiction, taxKind, parameters);

/// <summary>Ein Kind bei einer Steuerhoheit und Steuerart.</summary>
internal sealed class ChildContext(TaxpayerProfile profile, ChildAnswers child, Scope scope, JurisdictionId jurisdiction, TaxKind taxKind, TaxYearParameters parameters)
    : LineContext(profile, scope, jurisdiction, taxKind, parameters)
{
    public ChildAnswers Child => child;
}

/// <summary>Eine unterstützte Person bei einer Steuerhoheit und Steuerart.</summary>
internal sealed class SupportedPersonContext(TaxpayerProfile profile, SupportedPersonAnswers person, Scope scope, JurisdictionId jurisdiction, TaxKind taxKind, TaxYearParameters parameters)
    : LineContext(profile, scope, jurisdiction, taxKind, parameters)
{
    public SupportedPersonAnswers Person => person;
}

/// <summary>Zeilen, die alle Arten von Regeln gleich bilden.</summary>
internal static class RuleLines
{
    /// <summary>Den Abzug gibt es bei dieser Steuerhoheit nicht: eine Zeile für den Haushalt mit der ersten Steuerart.</summary>
    public static ResultLine NotOffered(JurisdictionId jurisdiction, TaxYearParameters parameters) =>
        new(jurisdiction, parameters.TaxKindsOf(jurisdiction)[0], Scope.Household, Applicability.NotOffered, null, null, null, [], [], []);
}
