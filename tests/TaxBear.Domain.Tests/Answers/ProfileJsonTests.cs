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

    /// <summary>Felder aller Teile, auch die Gesundheit bei Person und Kind und ein Verlust als negativer Betrag.</summary>
    [Fact]
    public void Fields_of_all_parts_are_read()
    {
        var result = Read(
            """
            {
              "living_arrangement": "concubinage",
              "partner_situation": ["employed", "in_education"],
              "net_income_be": 61500.50,
              "persons": [ { "birth_year": 1962, "reference_age_year": 2027, "self_employment_income": -3200, "workdays": 220, "diet": "coeliac" } ],
              "children": [ { "birth_month": 12, "holiday_care_weeks": 3, "care_minutes": "unknown" } ],
              "supported_persons": [ { "relationship": "parent", "care_needs": ["nursing_home"], "children_count": 0 } ]
            }
            """);

        Assert.Empty(result.Issues);
        var profile = result.Profile;
        Assert.Equal(Answer.Of(LivingArrangement.Concubinage), profile.LivingArrangement);
        Assert.Equal(Answer.Of(PartnerSituation.Employed | PartnerSituation.InEducation), profile.PartnerSituation);
        Assert.Equal(Answer.Of(61500.50m), profile.NetIncomeBe);
        var person = Assert.Single(profile.Persons);
        Assert.Equal(Answer.Of(-3200m), person.SelfEmploymentIncome);
        Assert.Equal(Answer.Of(220), person.Workdays);
        Assert.Equal(Answer.Of(Diet.Coeliac), person.Health.Diet);
        Assert.Equal(Answer.Of(64), person.AgeIn(2026));
        Assert.Equal(Answer.Of(-1), person.YearsSinceReferenceAgeIn(2026));
        var child = Assert.Single(profile.Children);
        Assert.Equal(Answer.Of(12), child.BirthMonth);
        Assert.Equal(Answer.Of(3), child.HolidayCareWeeks);
        Assert.Equal(Answer<int>.Unknown, child.Health.CareMinutes);
        Assert.Equal(Answer<Diet>.NotAsked, child.Health.Diet);
        var supported = Assert.Single(profile.SupportedPersons);
        Assert.Equal(Answer.Of(SupportedRelationship.Parent), supported.Relationship);
        Assert.Equal(Answer.Of(CareNeeds.NursingHome), supported.CareNeeds);
        Assert.Equal(Answer.Of(0), supported.ChildrenCount);
    }

    [Theory]
    [InlineData("[]", "", "Das Profil muss ein Objekt mit den Feldern des Haushalts sein.")]
    [InlineData("{}", "", "Das Feld «household.persons» braucht mindestens 1 Eintrag.")]
    [InlineData("""{ "persons": [{}], "hobby": 1 }""", "/hobby", "Das Feld «household.hobby» gibt es im Antwortmodell nicht.")]
    [InlineData("""{ "persons": [{ "shoe_size": 40 }] }""", "/persons/0/shoe_size", "Das Feld «person.shoe_size» gibt es im Antwortmodell nicht.")]
    [InlineData("""{ "persons": [{ "age": 40 }] }""", "/persons/0/age", "Das Feld «person.age» wird aus person.birth_year berechnet und steht nicht im Profil.")]
    [InlineData("""{ "persons": [{}], "children": [{ "age": 4 }] }""", "/children/0/age", "Das Feld «child.age» wird aus child.birth_year berechnet und steht nicht im Profil.")]
    [InlineData("""{ "persons": [{}], "resident_in_bern": "ja" }""", "/resident_in_bern", "«household.resident_in_bern» erwartet true, false oder unknown.")]
    [InlineData("""{ "persons": [{}], "resident_in_bern": null }""", "/resident_in_bern", "Der Wert von «household.resident_in_bern» ist leer. Lass das Feld weg (nicht gefragt) oder schreib unknown.")]
    [InlineData("""{ "persons": [{}], "marital_status": "Married" }""", "/marital_status", "«household.marital_status» erwartet einen der Werte single, married, separated, divorced, widowed oder unknown.")]
    [InlineData("""{ "persons": [{ "employment": "employed_main" }] }""", "/persons/0/employment", "«person.employment» erwartet eine Liste mit mindestens 1 Wert, ohne Wiederholungen, aus employed_main, employed_side, self_employed_main, self_employed_side, not_employed, retired oder unknown.")]
    [InlineData("""{ "persons": [{ "employment": ["employed_main", "angestellt"] }] }""", "/persons/0/employment", "«person.employment» erwartet eine Liste mit mindestens 1 Wert, ohne Wiederholungen")]
    [InlineData("""{ "persons": [{ "employment": [] }] }""", "/persons/0/employment", "«person.employment» erwartet eine Liste mit mindestens 1 Wert")]
    [InlineData("""{ "persons": [{ "commute": ["car", "car"] }] }""", "/persons/0/commute", "«person.commute» erwartet eine Liste ohne Wiederholungen aus")]
    [InlineData("""{ "persons": [{}], "children": [{ "birth_year": "2015" }] }""", "/children/0/birth_year", "«child.birth_year» erwartet ein Jahr als ganze Zahl ab 1900 oder unknown.")]
    [InlineData("""{ "persons": [{}], "children": [{ "birth_year": 1899 }] }""", "/children/0/birth_year", "«child.birth_year» erwartet ein Jahr als ganze Zahl ab 1900 oder unknown.")]
    [InlineData("""{ "persons": [{}], "children": [{ "birth_month": 13 }] }""", "/children/0/birth_month", "«child.birth_month» erwartet eine ganze Zahl von 1 bis 12 oder unknown.")]
    [InlineData("""{ "persons": [{}], "children": [{ "birth_month": 6.5 }] }""", "/children/0/birth_month", "«child.birth_month» erwartet eine ganze Zahl von 1 bis 12 oder unknown.")]
    [InlineData("""{ "persons": [{ "workdays": 367 }] }""", "/persons/0/workdays", "«person.workdays» erwartet eine ganze Zahl von 0 bis 366 oder unknown.")]
    [InlineData("""{ "persons": [{ "net_wage": -1 }] }""", "/persons/0/net_wage", "«person.net_wage» erwartet einen Betrag ab 0 oder unknown.")]
    [InlineData("""{ "persons": [{ "net_wage": "80000" }] }""", "/persons/0/net_wage", "«person.net_wage» erwartet einen Betrag ab 0 oder unknown.")]
    [InlineData("""{ "persons": [{ "public_transport_extra_time": 25 }] }""", "/persons/0/public_transport_extra_time", "«person.public_transport_extra_time» erwartet eine Zahl von 0 bis 24 oder unknown.")]
    [InlineData("""{ "persons": [{}], "children": [{ "residual_vision": 101 }] }""", "/children/0/residual_vision", "«child.residual_vision» erwartet eine Zahl von 0 bis 100 oder unknown.")]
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
