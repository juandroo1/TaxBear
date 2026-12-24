using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Rules;

/// <summary>
/// Teile von Regeln, die es nur in einem Teil der Steuerjahre gibt (Entscheidungsprotokoll vom 2026-12-23, Task 2.12): Was im
/// Steuerjahr gilt, sagen die Parameter des Abzugs im Katalog.
/// </summary>
public sealed class RuleVariantTests
{
    private static readonly ParameterRef Always = new(JurisdictionId.Be, "test.immer");
    private static readonly ParameterRef Old = new(JurisdictionId.Ch, "test.alt");
    private static readonly ParameterRef New = new(JurisdictionId.Ch, "test.neu");
    private static readonly ParameterRef NewToo = new(JurisdictionId.Ch, "test.neu_dazu");

    [Fact]
    public void Only_the_parts_of_the_year_count()
    {
        var rule = new TestRule();

        Assert.Equal(["household.a", "household.old", "household.shared"], rule.InputFieldsIn([Always, Old]));
        Assert.Equal([Always, Old], rule.ParametersIn([Always, Old]));
        Assert.Equal(["household.a", "household.new", "household.shared"], rule.InputFieldsIn([Always, New]));
        Assert.Equal([Always, New, NewToo], rule.ParametersIn([Always, New]));
        Assert.Equal(["household.a"], rule.InputFieldsIn([Always]));
    }

    [Fact]
    public void A_rule_without_parts_is_the_same_every_year()
    {
        var rule = RuleRegistry.All.Single(rule => rule.Id == "verheiratetenabzug");

        Assert.Empty(rule.Variants);
        Assert.Same(rule.InputFields, rule.InputFieldsIn([]));
        Assert.Same(rule.Parameters, rule.ParametersIn([]));
    }

    /// <summary>Was ein Teil nennt, steht auch in den Angaben der ganzen Regel, und sein Kennzeichen gehört zu ihm.</summary>
    [Fact]
    public void Parts_are_contained_in_the_whole_rule()
    {
        Assert.All(RuleRegistry.All.SelectMany(rule => rule.Variants.Select(variant => (Rule: rule, Variant: variant))), item =>
        {
            Assert.Subset(item.Rule.InputFields.ToHashSet(), item.Variant.InputFields.ToHashSet());
            Assert.Subset(item.Rule.Parameters.ToHashSet(), item.Variant.Parameters.ToHashSet());
            Assert.Contains(item.Variant.Marker, item.Variant.Parameters);
        });
    }

    private sealed class TestRule : IDeductionRule
    {
        public string Id => "test";

        public IReadOnlyCollection<string> InputFields => ["household.a", "household.old", "household.new", "household.shared"];

        public IReadOnlyCollection<ParameterRef> Parameters => [Always, Old, New, NewToo];

        public IReadOnlyCollection<RuleVariant> Variants =>
            [new(Old, ["household.old", "household.shared"], [Old]), new(New, ["household.new", "household.shared"], [New, NewToo])];

        public RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters parameters) => new(Id, [], []);
    }
}
