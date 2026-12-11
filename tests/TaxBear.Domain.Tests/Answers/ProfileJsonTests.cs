using System.Text.Json;

using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Tests.Answers;

/// <summary>Profil der Fallbeispiele als JSON: Felder des Haushalts oben, Listen als Einträge, unknown für «weiss nicht».</summary>
public sealed class ProfileJsonTests
{
    [Fact]
    public void Complete_profile_is_read()
    {
        var result = Read(
            """
            {
              "resident_in_bern": true,
              "full_year_liability": "unknown",
              "withholding_tax": false,
              "marital_status": "married",
              "persons": [ { "employment": ["employed_main", "self_employed_side"] }, { "employment": "unknown" } ],
              "children": [ { "birth_year": 2015 }, { "birth_year": "unknown" }, {} ],
              "supported_persons": [ {} ]
            }
            """);

        Assert.Empty(result.Issues);
        var profile = result.Profile;
        Assert.Equal(Answer.Of(true), profile.ResidentInBern);
        Assert.Equal(Answer<bool>.Unknown, profile.FullYearLiability);
        Assert.Equal(Answer.Of(false), profile.WithholdingTax);
        Assert.Equal(Answer<bool>.NotAsked, profile.OrdinaryTaxReturn);
        Assert.Equal(Answer.Of(MaritalStatus.Married), profile.MaritalStatus);
        Assert.Equal([Answer.Of(Employment.EmployedMain | Employment.SelfEmployedSide), Answer<Employment>.Unknown], profile.Persons.Select(person => person.Employment));
        Assert.Equal([Answer.Of(2015), Answer<int>.Unknown, Answer<int>.NotAsked], profile.Children.Select(child => child.BirthYear));
        Assert.Single(profile.SupportedPersons);
    }

    [Theory]
    [InlineData("[]", "", "Das Profil muss ein Objekt mit den Feldern des Haushalts sein.")]
    [InlineData("{}", "", "Das Feld «household.persons» braucht mindestens 1 Eintrag.")]
    [InlineData("""{ "persons": [{}], "hobby": 1 }""", "/hobby", "Das Feld «household.hobby» gibt es im Antwortmodell nicht.")]
    [InlineData("""{ "persons": [{ "age": 40 }] }""", "/persons/0/age", "Das Feld «person.age» gibt es im Antwortmodell nicht.")]
    [InlineData("""{ "persons": [{}], "children": [{ "age": 4 }] }""", "/children/0/age", "Das Feld «child.age» wird aus child.birth_year berechnet und steht nicht im Profil.")]
    [InlineData("""{ "persons": [{}], "resident_in_bern": "ja" }""", "/resident_in_bern", "«household.resident_in_bern» erwartet true, false oder unknown.")]
    [InlineData("""{ "persons": [{}], "resident_in_bern": null }""", "/resident_in_bern", "Der Wert von «household.resident_in_bern» ist leer. Lass das Feld weg (nicht gefragt) oder schreib unknown.")]
    [InlineData("""{ "persons": [{}], "marital_status": "Married" }""", "/marital_status", "«household.marital_status» erwartet einen der Werte single, married, separated, divorced, widowed oder unknown.")]
    [InlineData("""{ "persons": [{ "employment": "employed_main" }] }""", "/persons/0/employment", "«person.employment» erwartet eine Liste ohne Wiederholungen aus employed_main, employed_side, self_employed_main, self_employed_side, not_employed, retired oder unknown.")]
    [InlineData("""{ "persons": [{ "employment": ["employed_main", "angestellt"] }] }""", "/persons/0/employment", "«person.employment» erwartet eine Liste ohne Wiederholungen")]
    [InlineData("""{ "persons": [{}], "children": [{ "birth_year": "2015" }] }""", "/children/0/birth_year", "«child.birth_year» erwartet ein Jahr als ganze Zahl oder unknown.")]
    [InlineData("""{ "persons": [{}], "children": "unknown" }""", "/children", "Eine Liste kennt kein «unknown»; ohne Einträge ist «household.children» leer.")]
    [InlineData("""{ "persons": [{}], "children": {} }""", "/children", "«household.children» erwartet eine Liste von Einträgen mit den Feldern von child.")]
    [InlineData("""{ "persons": [{}], "children": [2015] }""", "/children/0", "Ein Eintrag von «household.children» ist ein Objekt mit den Feldern von child; ohne Antworten schreib {}.")]
    [InlineData("""{ "persons": [{}, {}, {}] }""", "/persons", "«household.persons» hat höchstens 2 Einträge.")]
    public void Invalid_profile_is_reported(string json, string pointer, string message)
    {
        var issue = Assert.Single(Read(json).Issues);

        Assert.Equal(pointer, issue.Pointer);
        Assert.StartsWith(message, issue.Message, StringComparison.Ordinal);
    }

    /// <summary>Alle Fehler eines Profils auf einmal, damit ein Fallbeispiel in einem Durchgang korrigiert werden kann.</summary>
    [Fact]
    public void All_issues_are_reported()
    {
        var issues = Read("""{ "hobby": 1, "marital_status": "ledig", "children": [{ "birth_year": 1.5 }] }""").Issues;

        Assert.Equal(["/hobby", "/marital_status", "/children/0/birth_year", ""], issues.Select(issue => issue.Pointer));
    }

    [Fact]
    public void Pointer_escapes_field_names()
    {
        Assert.Equal("/a~1b~0c", Assert.Single(Read("""{ "persons": [{}], "a/b~c": 1 }""").Issues).Pointer);
    }

    private static ProfileReadResult Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        return ProfileJson.Read(document.RootElement);
    }
}
