using System.Globalization;

using TaxBear.Domain.Answers;
using TaxBear.Web.Client.Questionnaire;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>Zahlen, Beträge und Jahre im Fragebogen: lesen mit den Grenzen von Feld und Frage, anzeigen in fester Schreibweise.</summary>
public sealed class NumberTextTests
{
    private static FieldDefinition NetWage => Field("person.net_wage");

    [Theory]
    [InlineData("1250", "1250")]
    [InlineData("1'250.50", "1250.50")]
    [InlineData("1’250,5", "1250.5")]
    [InlineData(" 85 000 ", "85000")]
    [InlineData("85 000,05", "85000.05")]
    [InlineData("85 000", "85000")]
    [InlineData("0", "0")]
    public void Amounts_accept_the_usual_spellings(string text, string expected)
    {
        var reading = NumberText.Read(text, NetWage);

        Assert.True(reading.IsValid);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), reading.Value);
    }

    [Theory]
    [InlineData("12.345")]
    [InlineData("1,250.50")]
    [InlineData("-100")]
    [InlineData("abc")]
    [InlineData("12a")]
    [InlineData("1.")]
    [InlineData(".5")]
    [InlineData("--1")]
    [InlineData("1-2")]
    [InlineData("CHF 100")]
    public void Other_amounts_are_reported(string text)
    {
        Assert.Equal(new NumberReading(null, NumberProblem.Amount), NumberText.Read(text, NetWage));
    }

    [Theory]
    [InlineData("-3'200", "-3200")]
    [InlineData("−3200", "-3200")]
    public void A_loss_may_be_negative(string text, string expected)
    {
        var reading = NumberText.Read(text, Field("person.self_employment_income"));

        Assert.True(reading.IsValid);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), reading.Value);
    }

    [Fact]
    public void Whole_numbers_check_format_and_limits()
    {
        var workdays = Field("person.workdays");

        Assert.Equal(new NumberReading(220m, NumberProblem.None), NumberText.Read("220", workdays));
        Assert.Equal(new NumberReading(null, NumberProblem.Integer), NumberText.Read("2.5", workdays));
        Assert.Equal(new NumberReading(null, NumberProblem.Integer), NumberText.Read("-1", workdays));
        Assert.Equal(new NumberReading(null, NumberProblem.Range, 0m, 366m), NumberText.Read("400", workdays));
    }

    [Fact]
    public void Numbers_may_have_decimals()
    {
        var extraTime = Field("person.public_transport_extra_time");

        Assert.Equal(new NumberReading(1.5m, NumberProblem.None), NumberText.Read("1.5", extraTime));
        Assert.Equal(new NumberReading(1.5m, NumberProblem.None), NumberText.Read("1,5", extraTime));
        Assert.Equal(new NumberReading(null, NumberProblem.Number), NumberText.Read("x", extraTime));
        Assert.Equal(new NumberReading(null, NumberProblem.Range, 0m, 24m), NumberText.Read("25", extraTime));
    }

    [Fact]
    public void The_tighter_limit_of_field_and_question_applies()
    {
        Assert.Equal(new NumberReading(null, NumberProblem.Range, 0m, 5m), NumberText.Read("10", Field("person.workdays"), questionMaximum: 5));
        Assert.Equal(new NumberReading(null, NumberProblem.Minimum, 10m), NumberText.Read("5", NetWage, questionMinimum: 10));
        Assert.Equal(new NumberReading(null, NumberProblem.Maximum, null, 100m), NumberText.Read("500", Field("person.self_employment_income"), questionMaximum: 100));
    }

    [Theory]
    [InlineData("2015", true)]
    [InlineData(" 2015 ", true)]
    [InlineData("15", false)]
    [InlineData("20 15", false)]
    [InlineData("2'015", false)]
    [InlineData("2015.0", false)]
    public void Years_have_four_digits(string text, bool valid)
    {
        var reading = NumberText.Read(text, Field("child.birth_year"));

        Assert.Equal(valid ? new NumberReading(2015m, NumberProblem.None) : new NumberReading(null, NumberProblem.YearFormat), reading);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("2", 2)]
    [InlineData("20", 20)]
    public void Counts_are_whole_numbers_up_to_the_maximum(string text, int expected)
    {
        Assert.Equal(new NumberReading(expected, NumberProblem.None), NumberText.ReadCount(text, 20));
    }

    [Theory]
    [InlineData("21", NumberProblem.Range)]
    [InlineData("1.5", NumberProblem.Integer)]
    [InlineData("-1", NumberProblem.Integer)]
    [InlineData("x", NumberProblem.Integer)]
    public void Other_counts_are_reported(string text, NumberProblem problem)
    {
        var reading = NumberText.ReadCount(text, 20);

        Assert.Null(reading.Value);
        Assert.Equal(problem, reading.Problem);
        Assert.Equal(problem == NumberProblem.Range ? 20m : null, reading.Maximum);
    }

    [Theory]
    [InlineData("6000", FieldKind.Amount, "6'000")]
    [InlineData("1250.5", FieldKind.Amount, "1'250.50")]
    [InlineData("1250.555", FieldKind.Amount, "1'250.56")]
    [InlineData("-3200", FieldKind.Amount, "-3'200")]
    [InlineData("-0.5", FieldKind.Amount, "-0.50")]
    [InlineData("2026", FieldKind.Year, "2026")]
    [InlineData("1.5", FieldKind.Number, "1.5")]
    [InlineData("1234567.125", FieldKind.Number, "1'234'567.125")]
    [InlineData("0", FieldKind.Number, "0")]
    public void Display_uses_apostrophes_and_a_decimal_point(string value, FieldKind kind, string expected)
    {
        Assert.Equal(expected, NumberText.Format(decimal.Parse(value, CultureInfo.InvariantCulture), kind));
    }

    [Fact]
    public void Display_and_reading_do_not_depend_on_the_culture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            Assert.Equal("1'250.50", NumberText.Format(1250.5m, FieldKind.Amount));
            Assert.Equal(1250.5m, NumberText.Read(NumberText.Format(1250.5m, FieldKind.Amount), NetWage).Value);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private static FieldDefinition Field(string path) => AnswerModel.Find(path) ?? throw new InvalidOperationException($"Das Feld {path} gibt es nicht.");
}
