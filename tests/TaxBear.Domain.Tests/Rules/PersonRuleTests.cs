using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules;

/// <summary>
/// Was alle Regeln je Person gemeinsam haben: eine Zeile je Person, Steuerhoheit und Steuerart, «gibt es nicht», wo der
/// Abzug fehlt, und nichts, wenn er im Katalog des Jahrs fehlt (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
public sealed class PersonRuleTests
{
    private static readonly PersonAnswers Learner = new()
    {
        FurtherEducation = Answer.Of(true),
        FurtherEducationAmount = Answer.Of(4000m),
        UpperSecondaryDegree = Answer.Of(true),
    };

    [Fact]
    public void Each_person_jurisdiction_and_tax_kind_gets_a_line()
    {
        var harness = new RuleHarness("weiterbildung");

        var lines = harness.Evaluate(RuleHarness.Couple(Learner, Learner with { FurtherEducation = Answer.Of(false) })).Lines;

        Assert.Equal(
            ["be income person:1", "be income person:2", "ch income person:1", "ch income person:2"],
            [.. lines.Select(line => $"{line.Jurisdiction} {TaxKinds.Names.NameOf(line.TaxKind)} {line.Scope}")]);
    }

    [Fact]
    public void Jurisdiction_without_the_deduction_gets_a_household_line()
    {
        var harness = new RuleHarness("weiterbildung", deduction: entry => entry with
        {
            Jurisdictions = entry.Jurisdictions.Where(pair => pair.Key == "be").ToDictionary(pair => pair.Key, pair => pair.Value),
        });

        var lines = harness.Evaluate(RuleHarness.Single(Learner)).Lines;

        Assert.Equal(
            ["be income person:1 likely", "ch income household not_offered"],
            [.. lines.Select(line => $"{line.Jurisdiction} {TaxKinds.Names.NameOf(line.TaxKind)} {line.Scope} {Applicabilities.Names.NameOf(line.Status)}")]);
        Assert.Empty(lines[1].UsedParameters);
    }

    [Fact]
    public void Deduction_missing_in_the_catalog_gives_nothing()
    {
        var harness = new RuleHarness("weiterbildung", deduction: _ => null);

        var evaluation = harness.Evaluate(RuleHarness.Single(Learner));

        Assert.Equal("weiterbildung", evaluation.RuleId);
        Assert.Empty(evaluation.Lines);
        Assert.Empty(evaluation.Tips);
    }

    [Fact]
    public void Household_without_persons_gets_no_lines()
    {
        Assert.Empty(new RuleHarness("weiterbildung").Evaluate(new TaxpayerProfile()).Lines);
    }

    [Fact]
    public void Not_applicable_lines_carry_nothing()
    {
        var line = new RuleHarness("weiterbildung").Line(Learner with { FurtherEducation = Answer.Of(false) }, JurisdictionId.Be);

        Assert.Equal(Applicability.NotApplicable, line.Status);
        Assert.Null(line.Limit);
        Assert.Null(line.Deductible);
        Assert.Null(line.Calculation);
        Assert.Empty(line.OpenAnswers);
        Assert.Empty(line.OpenQuestions);
        Assert.Empty(line.UsedParameters);
    }

    [Fact]
    public void Every_rule_is_registered_once()
    {
        Assert.Equal(
            [
                "ahv-nichterwerbstaetige",
                "alleinstehende",
                "allgemeiner-abzug",
                "auswaertige-ausbildung",
                "auswaertige-verpflegung",
                "behinderungskosten",
                "berufskosten-nebenerwerb",
                "bv-beitraege",
                "checkliste-geschaeftsaufwand",
                "fahrkosten",
                "grundstueckskosten",
                "kinderabzug",
                "kinderalimente",
                "kinderdrittbetreuung",
                "kleine-einkommen",
                "krankheitskosten",
                "parteibeitraege",
                "pk-einkauf",
                "saeule-3a",
                "saeule-3a-einkauf",
                "schuldzinsen",
                "sozialversicherung-selbstaendige",
                "uebrige-berufskosten",
                "unterhalt-ehegatte",
                "unterstuetzungsabzug",
                "vergabungen",
                "verheiratetenabzug",
                "versicherungsabzug",
                "weiterbildung",
                "wochenaufenthalt",
                "zweiverdienerabzug",
            ],
            [.. RuleRegistry.All.Select(rule => rule.Id).Order(StringComparer.Ordinal)]);
    }
}
