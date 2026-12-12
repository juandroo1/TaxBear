using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Erfundene Regel zum Testabzug des Testkatalogs (<c>CatalogFixture</c>), nur für Tests der Infrastruktur: je Person
/// erfüllt bei unselbständigem Haupterwerb, «Bitte prüfen» bei «weiss nicht», sonst nicht anwendbar. Ob es den Abzug
/// gibt, ob automatisch und mit welchem Höchstbetrag, kommt aus dem Katalog.
/// </summary>
internal sealed class TestRule : IDeductionRule
{
    public string Id => "testabzug";

    public IReadOnlyCollection<string> InputFields { get; } = ["household.persons", "person.employment"];

    public IReadOnlyCollection<ParameterRef> Parameters { get; } = [ParameterRef.Parse("be:testabzug.max"), ParameterRef.Parse("ch:testabzug.max")];

    public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters)
    {
        if (parameters.Offer(Id) is not { } offer)
        {
            return new RuleEvaluation(Id, [], []);
        }

        var lines = new List<ResultLine>();
        foreach (var jurisdiction in parameters.Jurisdictions)
        {
            if (!offer.Jurisdictions.TryGetValue(jurisdiction, out var offered))
            {
                lines.Add(new ResultLine(jurisdiction, parameters.TaxKindsOf(jurisdiction)[0], Scope.Household, Applicability.NotOffered, null, null, null, [], [], []));
                continue;
            }

            var max = new ParameterRef(jurisdiction, "testabzug.max");
            for (var number = 1; number <= profile.Persons.Count; number++)
            {
                var employment = profile.Persons[number - 1].Employment;
                foreach (var taxKind in offered.TaxKinds)
                {
                    var scope = Scope.Person(number);
                    lines.Add(employment.State switch
                    {
                        AnswerState.Answered when (employment.Value & Employment.EmployedMain) != 0 => new ResultLine(
                            jurisdiction, taxKind, scope, offered.Automatic ? Applicability.Automatic : Applicability.Likely, parameters.Number(max), null, null, [], [], [max]),
                        AnswerState.Unknown => new ResultLine(
                            jurisdiction, taxKind, scope, Applicability.NeedsCheck, null, null, null, [new MessageRef("bitte_pruefen")], [], []),
                        _ => new ResultLine(jurisdiction, taxKind, scope, Applicability.NotApplicable, null, null, null, [], [], []),
                    });
                }
            }
        }

        return new RuleEvaluation(Id, lines, []);
    }
}

/// <summary>Regel mit frei wählbaren Angaben und Auswertung, für Verstösse gegen den Vertrag.</summary>
internal sealed class DelegateRule(
    string id,
    IReadOnlyCollection<string> inputFields,
    IReadOnlyCollection<ParameterRef> parameters,
    Func<TaxpayerProfile, TaxYearParameters, RuleEvaluation> evaluate) : IDeductionRule
{
    public string Id => id;

    public IReadOnlyCollection<string> InputFields => inputFields;

    public IReadOnlyCollection<ParameterRef> Parameters => parameters;

    public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters) => evaluate(profile, parameters);
}
