using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Unterstützungsabzug (abzuege.md, Abschnitt K; Entscheidungsprotokoll vom 2026-12-13, Task 2.8): ein fester Betrag je
/// unterstützte erwerbsunfähige und bedürftige Person, wenn die Leistungen ihn mindestens erreichen, und für ein volljähriges
/// Kind, dessen anderer Elternteil den Kinderabzug hat. Eine Zeile je unterstützte Person und je Kind; die Bedingungen prüft
/// <see cref="SupportDeduction"/>.
/// </summary>
internal sealed class UnterstuetzungsabzugRule : IDeductionRule
{
    public string Id => "unterstuetzungsabzug";

    public IReadOnlyCollection<string> InputFields { get; } =
        [.. SupportDeduction.SupportedPersonFields.Concat(SupportDeduction.ChildFields).Distinct()];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel prüft, ob der Kinderabzug für ein Kind zulässig ist; sie stehen deshalb auch
    /// beim Unterstützungsabzug im Katalog (Entscheidungsprotokoll vom 2026-12-13, Task 2.8).
    /// </summary>
    public IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        .. SupportDeduction.Keys.Select(key => new ParameterRef(JurisdictionId.Be, key)),
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Be, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Be, ChildAllocation.WealthLimit),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        .. SupportDeduction.Keys.Select(key => new ParameterRef(JurisdictionId.Ch, key)),
        new(JurisdictionId.Ch, ChildAllocation.MajorityAge),
        new(JurisdictionId.Ch, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Ch, ChildAllocation.WealthLimit),
    ];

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
                for (var index = 0; index < profile.SupportedPersons.Count; index++)
                {
                    var person = new SupportedPersonContext(
                        profile, profile.SupportedPersons[index], Scope.SupportedPerson(index + 1), jurisdiction, taxKind, parameters);
                    lines.Add(person.ToLine(SupportDeduction.ForSupportedPerson(person)));
                }

                for (var index = 0; index < profile.Children.Count; index++)
                {
                    var child = new ChildContext(profile, profile.Children[index], Scope.Child(index + 1), jurisdiction, taxKind, parameters);
                    lines.Add(child.ToLine(SupportDeduction.ForChild(child)));
                }
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }
}
