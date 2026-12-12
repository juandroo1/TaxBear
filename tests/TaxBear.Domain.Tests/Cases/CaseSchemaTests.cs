using LateApexEarlySpeed.Json.Schema;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Keywords;

using TaxBear.Catalog.Yaml;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Das erzeugte Schema für Editoren nimmt gültige Fälle an und weist typische Fehler zurück.</summary>
public sealed class CaseSchemaTests
{
    private static readonly JsonValidator Validator = new(CaseSchema.Text(), new JsonValidatorOptions { DefaultDialect = DialectKind.Draft7 });

    [Theory]
    [InlineData(CaseWorkspace.Employed)]
    [InlineData(CaseWorkspace.NotEmployed)]
    [InlineData("title: \"Grenzen\"\nprofile:\n  net_income_be: 0\n  persons:\n    - self_employment_income: -5000\n      workdays: 366\n      vehicle_distance: 12.5\n      care_minutes: unknown\n  children:\n    - birth_year: 1900\n      birth_month: 12\n      residual_vision: 0\n  supported_persons:\n    - children_count: 0\nexpected: {}")]
    [InlineData("title: \"Alles\"\nprofile:\n  resident_in_bern: true\n  full_year_liability: unknown\n  withholding_tax: false\n  ordinary_tax_return: true\n  marital_status: married\n  persons:\n    - employment: [employed_main, self_employed_side]\n    - employment: unknown\n  children:\n    - birth_year: 2015\n    - birth_year: unknown\n    - {}\n  supported_persons:\n    - {}\nexpected: {}")]
    public void Valid_case_matches_the_schema(string yaml)
    {
        Assert.True(Validate(yaml), yaml);
    }

    [Theory]
    [InlineData("marital_status: single", "marital_status: verheiratet")]
    [InlineData("marital_status: single", "hobby: true")]
    [InlineData("employment: [employed_main]", "employment: [employed_main, employed_main]")]
    [InlineData("employment: [employed_main]", "employment: angestellt")]
    [InlineData("  persons:\n    - employment: [employed_main]\n", "")]
    [InlineData("    - employment: [employed_main]\n", "    - employment: [employed_main]\n    - {}\n    - {}\n")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - age: 5\n")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - birth_year: 2010.5\n")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - birth_year: 1899\n")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - birth_month: 13\n")]
    [InlineData("employment: [employed_main]", "employment: [employed_main]\n      workdays: 220.5")]
    [InlineData("employment: [employed_main]", "employment: [employed_main]\n      net_wage: -1")]
    [InlineData("employment: [employed_main]", "employment: [employed_main]\n      residual_vision: 101")]
    [InlineData("status: likely", "status: maybe")]
    [InlineData("scope: \"person:1\", status: likely", "scope: \"person:0\", status: likely")]
    [InlineData("tax_kind: income", "tax_kind: einkommen")]
    [InlineData("status: automatic, limit: 0.7", "status: automatic, limit: -1")]
    [InlineData("    reason: \"Unselbständiger Haupterwerb.\"\n", "")]
    [InlineData("  testabzug:\n", "  Testabzug:\n")]
    public void Invalid_case_does_not_match_the_schema(string old, string replacement)
    {
        Assert.Contains(old, CaseWorkspace.Employed, StringComparison.Ordinal);

        Assert.False(Validate(CaseWorkspace.Employed.Replace(old, replacement, StringComparison.Ordinal)));
    }

    private static bool Validate(string yaml) =>
        Validator.Validate(YamlJsonReader.Read(yaml).Root?.ToJsonString() ?? "null").IsValid;
}
