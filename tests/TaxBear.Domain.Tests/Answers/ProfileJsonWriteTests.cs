using System.Text.Json;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Answers;

/// <summary>
/// Profil als JSON schreiben (Task 3.2): im Format der Fallbeispiele, so dass <see cref="ProfileJson.Read"/> es ohne Fehler
/// und unverändert zurückliest. Im selben Format speichert der Fragebogen die Antworten im sessionStorage.
/// </summary>
public sealed class ProfileJsonWriteTests
{
    public static TheoryData<int> Years => RepositoryCases.Years;

    /// <summary>Jeder Fall im Repository übersteht Schreiben und Lesen: dieselben Antworten, derselbe Text.</summary>
    [Theory]
    [MemberData(nameof(Years))]
    public void Every_case_survives_writing_and_reading(int taxYear)
    {
        var cases = RepositoryCases.Cases(taxYear).Cases;
        Assert.All(cases, @case =>
        {
            var json = ProfileJson.Write(@case.Profile);
            var result = ProfileJson.Read(JsonDocument.Parse(json).RootElement);

            Assert.Empty(result.Issues);
            Assert.Equal(Answers(@case.Profile), Answers(result.Profile));
            Assert.Equal(json, ProfileJson.Write(result.Profile));
        });
    }

    [Fact]
    public void Profile_is_written_in_the_case_format()
    {
        var profile = new TaxpayerProfile
        {
            ResidentInBern = Answer.Of(true),
            WithholdingTax = Answer<bool>.Unknown,
            MaritalStatus = Answer.Of(MaritalStatus.Married),
            Persons =
            [
                new PersonAnswers { Employment = Answer.Of(Employment.EmployedMain | Employment.SelfEmployedSide), NetWage = Answer.Of(84250.35m) },
                new PersonAnswers { Employment = Answer<Employment>.Unknown, SelfEmploymentIncome = Answer.Of(-3200m) },
            ],
            Children = [new ChildAnswers { BirthYear = Answer.Of(2015) }, new ChildAnswers()],
        };

        var root = JsonDocument.Parse(ProfileJson.Write(profile)).RootElement;

        Assert.True(root.GetProperty("resident_in_bern").GetBoolean());
        Assert.Equal("unknown", root.GetProperty("withholding_tax").GetString());
        Assert.Equal("married", root.GetProperty("marital_status").GetString());
        Assert.False(root.TryGetProperty("full_year_liability", out _));
        var persons = root.GetProperty("persons");
        Assert.Equal(["employed_main", "self_employed_side"], persons[0].GetProperty("employment").EnumerateArray().Select(value => value.GetString()));
        Assert.Equal("84250.35", persons[0].GetProperty("net_wage").GetRawText());
        Assert.Equal("unknown", persons[1].GetProperty("employment").GetString());
        Assert.Equal(-3200m, persons[1].GetProperty("self_employment_income").GetDecimal());
        Assert.Equal(2015, root.GetProperty("children")[0].GetProperty("birth_year").GetInt32());
        Assert.Equal(JsonValueKind.Object, root.GetProperty("children")[1].ValueKind);
        Assert.Empty(root.GetProperty("children")[1].EnumerateObject());
    }

    /// <summary>Berechnete Felder wie das Alter und leere Listen stehen nicht im Profil; «nicht gefragt» fehlt.</summary>
    [Fact]
    public void Derived_fields_empty_lists_and_unasked_answers_are_left_out()
    {
        var profile = new TaxpayerProfile { Persons = [new PersonAnswers { BirthYear = Answer.Of(1960) }] };

        Assert.Equal("""{"persons":[{"birth_year":1960}]}""", ProfileJson.Write(profile));
    }

    [Fact]
    public void Writer_writes_into_an_open_document()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("answers");
            ProfileJson.Write(writer, new TaxpayerProfile { Persons = [new PersonAnswers()] });
            writer.WriteEndObject();
        }

        Assert.Equal("""{"answers":{"persons":[{}]}}""", System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    /// <summary>Alle Antworten eines Profils mit Bezug, ohne berechnete Felder; Listen mit der Zahl ihrer Einträge.</summary>
    private static List<string> Answers(TaxpayerProfile profile)
    {
        var answers = new List<string>();
        Add(Scope.Household, profile, ScopeKind.Household);
        foreach (var kind in new[] { ScopeKind.Person, ScopeKind.Child, ScopeKind.SupportedPerson })
        {
            var items = AnswerModel.Items(profile, kind);
            answers.Add($"{ScopeKinds.Names.NameOf(kind)}: {items.Count}");
            for (var index = 0; index < items.Count; index++)
            {
                Add(Scope.Of(kind, index + 1), items[index], kind);
            }
        }

        return answers;

        void Add(Scope scope, object entity, ScopeKind kind)
        {
            foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived && field.Kind != FieldKind.List))
            {
                answers.Add($"{scope} {field.Path} = {field.Read(entity, 2026)}");
            }
        }
    }
}
