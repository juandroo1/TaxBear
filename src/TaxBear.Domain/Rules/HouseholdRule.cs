using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules;

/// <summary>
/// Regel für einen Abzug je Haushalt (plan.md, Abschnitt 3, «Regeln»): eine Zeile je Steuerhoheit und Steuerart, bei der es
/// den Abzug gibt, sonst eine Zeile «gibt es nicht». Fehlt der Abzug im Katalog des Steuerjahrs, liefert die Regel nichts
/// (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
internal abstract class HouseholdRule : IDeductionRule
{
    public abstract string Id { get; }

    public abstract IReadOnlyCollection<string> InputFields { get; }

    public abstract IReadOnlyCollection<ParameterRef> Parameters { get; }

    public virtual IReadOnlyCollection<RuleVariant> Variants => [];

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

            foreach (var taxKind in offered.TaxKinds)
            {
                var household = new HouseholdContext(profile, jurisdiction, taxKind, parameters);
                lines.Add(household.ToLine(Evaluate(household)));
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }

    /// <summary>Die Zeile des Haushalts bei der Steuerhoheit und Steuerart von <paramref name="household"/>.</summary>
    protected abstract LineDraft Evaluate(HouseholdContext household);
}

/// <summary>
/// Regel für einen Abzug je Kind (plan.md, Abschnitt 3, «Regeln»): eine Zeile je Kind, Steuerhoheit und Steuerart, bei der
/// es den Abzug gibt, sonst eine Zeile «gibt es nicht». Fehlt der Abzug im Katalog des Steuerjahrs, liefert die Regel nichts.
/// </summary>
internal abstract class ChildRule : IDeductionRule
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

            for (var index = 0; index < profile.Children.Count; index++)
            {
                foreach (var taxKind in offered.TaxKinds)
                {
                    var child = new ChildContext(profile, profile.Children[index], Scope.Child(index + 1), jurisdiction, taxKind, parameters);
                    lines.Add(child.ToLine(Evaluate(child)));
                }
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }

    /// <summary>Die Zeile eines Kindes bei der Steuerhoheit und Steuerart von <paramref name="child"/>.</summary>
    protected abstract LineDraft Evaluate(ChildContext child);
}
