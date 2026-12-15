using TaxBear.Domain.Answers;
using TaxBear.Web.Client.State;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Der Eintrag im sessionStorage: Version, Steuerjahr, Stelle, besuchte Karten, geschickte Nachrichten für die
/// Nutzungszahlen und Antworten im Format der Fallbeispiele.
/// </summary>
public sealed class StoredQuestionnaireTests
{
    private const string Stored =
        """{"version":1,"taxYear":2026,"position":"haushalt@household","visited":["steuerpflicht@household"],"answers":{"resident_in_bern":true,"persons":[{"birth_year":1990,"pillar_3a":"unknown"}]}}""";

    [Fact]
    public void Empty_state_has_one_person_without_answers()
    {
        Assert.Equal("""{"version":1,"visited":[],"answers":{"persons":[{}]}}""", StoredQuestionnaire.Write(StoredQuestionnaire.Empty));
    }

    [Fact]
    public void Entry_is_read_and_written_unchanged()
    {
        var read = StoredQuestionnaire.Read(Stored);

        Assert.Equal(2026, read.TaxYear);
        Assert.Equal("haushalt@household", read.Position);
        Assert.Equal(["steuerpflicht@household"], read.Visited);
        Assert.True(read.Answers.ResidentInBern.Value);
        Assert.Equal(1990, read.Answers.Persons[0].BirthYear.Value);
        Assert.True(read.Answers.Persons[0].Pillar3a.IsUnknown);
        Assert.Equal(Stored, StoredQuestionnaire.Write(read));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{kaputt")]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("""{"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":2,"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":"1","answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1.5,"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1}""")]
    [InlineData("""{"version":1,"taxYear":"2026","answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"taxYear":2026.5,"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"position":4,"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"visited":"steuerpflicht@household","answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"visited":[1],"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"reported":"started","answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"reported":[1],"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"reported":[null],"answers":{"persons":[{}]}}""")]
    [InlineData("""{"version":1,"answers":{}}""")]
    [InlineData("""{"version":1,"answers":5}""")]
    [InlineData("""{"version":1,"answers":[]}""")]
    [InlineData("""{"version":1,"answers":{"erfunden":true,"persons":[{}]}}""")]
    [InlineData("""{"version":1,"answers":{"resident_in_bern":"ja","persons":[{}]}}""")]
    [InlineData("""{"version":1,"answers":{"persons":[{"birth_year":null}]}}""")]
    public void Missing_damaged_or_other_versions_give_the_empty_state(string? stored)
    {
        Assert.Same(StoredQuestionnaire.Empty, StoredQuestionnaire.Read(stored));
    }

    /// <summary>
    /// Die geschickten Nachrichten stehen zwischen den besuchten Karten und den Antworten; ohne Nachricht fehlt das Feld,
    /// so bleibt ein Eintrag ohne sie gleich wie vor Task 5.3.
    /// </summary>
    [Fact]
    public void Reported_messages_are_read_and_written_and_left_out_without_any()
    {
        const string WithReported =
            """{"version":1,"taxYear":2026,"position":"uebersicht","visited":["steuerpflicht@household"],"reported":["completed","started"],"answers":{"persons":[{}]}}""";

        var read = StoredQuestionnaire.Read(WithReported);

        Assert.Equal(["completed", "started"], read.Reported);
        Assert.Equal(WithReported, StoredQuestionnaire.Write(read));
        Assert.Empty(StoredQuestionnaire.Read(Stored).Reported);
        Assert.DoesNotContain("reported", StoredQuestionnaire.Write(StoredQuestionnaire.Read(Stored)), StringComparison.Ordinal);
    }

    [Fact]
    public void Answers_can_be_stored_without_tax_year_and_position()
    {
        var read = StoredQuestionnaire.Read("""{"version":1,"answers":{"persons":[{}]}}""");

        Assert.Null(read.TaxYear);
        Assert.Null(read.Position);
        Assert.Empty(read.Visited);
        Assert.Equal(StoredQuestionnaire.Write(StoredQuestionnaire.Empty), StoredQuestionnaire.Write(read));
    }

    [Fact]
    public void Empty_answers_follow_the_case_format()
    {
        Assert.Empty(ProfileJson.Read(System.Text.Json.JsonDocument.Parse("""{"persons":[{}]}""").RootElement).Issues);
        Assert.Single(StoredQuestionnaire.EmptyAnswers.Persons);
    }
}
