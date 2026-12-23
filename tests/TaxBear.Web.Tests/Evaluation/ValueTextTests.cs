using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

using TaxBear.Domain;
using TaxBear.Domain.Evaluation;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;
using TaxBear.Web.Client.Evaluation;
using TaxBear.Web.Client.Resources;

namespace TaxBear.Web.Tests.Evaluation;

/// <summary>Schreibweise der Werte und Vermerke in der Auswertung (Entscheidungsprotokoll vom 2026-12-14, Task 4.1).</summary>
public sealed class ValueTextTests : IDisposable
{
    private static readonly JurisdictionId Be = JurisdictionId.Be;
    private static readonly JurisdictionId Ch = JurisdictionId.Ch;

    private readonly ServiceProvider provider = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();

    private IStringLocalizer<Texts> Texts => provider.GetRequiredService<IStringLocalizer<Texts>>();

    public void Dispose() => provider.Dispose();

    [Theory]
    [InlineData("7258", Unit.Chf, "CHF 7'258")]
    [InlineData("1234.5", Unit.Chf, "CHF 1'234.50")]
    [InlineData("1234567", Unit.Chf, "CHF 1'234'567")]
    [InlineData("0.7", Unit.ChfPerKm, "CHF 0.70 pro km")]
    [InlineData("15", Unit.ChfPerDay, "CHF 15 pro Tag")]
    [InlineData("125", Unit.ChfPerWeek, "CHF 125 pro Woche")]
    [InlineData("3", Unit.Percent, "3 Prozent")]
    [InlineData("2.5", Unit.Percent, "2.5 Prozent")]
    [InlineData("1", Unit.Years, "1 Jahr")]
    [InlineData("5", Unit.Years, "5 Jahre")]
    [InlineData("1", Unit.Days, "1 Tag")]
    [InlineData("180", Unit.Days, "180 Tage")]
    [InlineData("1", Unit.Hours, "1 Stunde")]
    [InlineData("1.5", Unit.Hours, "1.5 Stunden")]
    [InlineData("1", Unit.MinutesPerDay, "1 Minute pro Tag")]
    [InlineData("60", Unit.MinutesPerDay, "60 Minuten pro Tag")]
    [InlineData("55", Unit.Decibel, "55 Dezibel")]
    [InlineData("0.4", Unit.Visus, "0.4")]
    [InlineData("12", Unit.Degree, "12 Grad")]
    [InlineData("3", Unit.Count, "3")]
    [InlineData("2", Unit.Level, "2")]
    [InlineData("2025", Unit.CalendarYear, "2025")]
    [InlineData("12000", null, "12'000")]
    public void Values_are_written_with_their_units(string number, Unit? unit, string expected)
    {
        var value = new DisplayValue(decimal.Parse(number, System.Globalization.CultureInfo.InvariantCulture), null, unit);

        Assert.Equal(expected, ValueText.Format(Texts, value));
    }

    [Theory]
    [InlineData(1, 1, "1. Januar")]
    [InlineData(6, 30, "30. Juni")]
    [InlineData(12, 31, "31. Dezember")]
    public void Days_of_the_year_name_their_month(int month, int day, string expected) =>
        Assert.Equal(expected, ValueText.Format(Texts, new DisplayValue(null, new MonthDay(month, day), Unit.MonthDay)));

    /// <summary>Stand der Daten auf Startseite und «So funktioniert TaxBear» (Task 5.1).</summary>
    [Theory]
    [InlineData(2027, 1, 15, "15. Januar 2027")]
    [InlineData(2026, 12, 1, "1. Dezember 2026")]
    [InlineData(2099, 6, 30, "30. Juni 2099")]
    public void Dates_name_day_month_and_year(int year, int month, int day, string expected) =>
        Assert.Equal(expected, ValueText.Date(Texts, new DateOnly(year, month, day)));

    [Fact]
    public void Every_month_has_its_name()
    {
        var names = Enumerable.Range(1, 12).Select(month => ValueText.Format(Texts, new DisplayValue(null, new MonthDay(month, 1), Unit.MonthDay)));

        Assert.Equal(
            ["1. Januar", "1. Februar", "1. März", "1. April", "1. Mai", "1. Juni", "1. Juli", "1. August", "1. September", "1. Oktober", "1. November", "1. Dezember"],
            names);
    }

    [Fact]
    public void Texts_join_their_pieces_and_mark_missing_values()
    {
        var text = new ResolvedText(
        [
            TextSegment.Literal("Höchstens "),
            TextSegment.Of(new DisplayValue(7258, null, Unit.Chf)),
            TextSegment.Literal(" oder "),
            TextSegment.Missing,
            TextSegment.Literal("."),
        ]);

        Assert.Equal("Höchstens CHF 7'258 oder [Wert fehlt].", ValueText.Format(Texts, text));
        Assert.Equal("[Wert fehlt]", ValueText.Format(Texts, new DisplayValue(null, null, Unit.Chf)));
    }

    [Fact]
    public void Statements_name_the_jurisdiction_they_concern()
    {
        var text = new ResolvedText([TextSegment.Literal("Belege beilegen.")]);

        Assert.Equal("Belege beilegen.", ValueText.Statement(Texts, StatementNote.None, [], text));
        Assert.Equal("Nur Kanton: Belege beilegen.", ValueText.Statement(Texts, StatementNote.Only, [Be], text));
        Assert.Equal("Nur Bund: Belege beilegen.", ValueText.Statement(Texts, StatementNote.Only, [Ch], text));
        Assert.Equal("Kanton: Belege beilegen.", ValueText.Statement(Texts, StatementNote.Jurisdiction, [Be], text));
        Assert.Equal("Bund: Belege beilegen.", ValueText.Statement(Texts, StatementNote.Jurisdiction, [Ch], text));
        Assert.Equal("Belege beilegen.", ValueText.Statement(Texts, StatementNote.OneSided, [Ch], text));
        Assert.Equal("Steht nur in Quellen des Kantons.", ValueText.OneSidedNote(Texts, StatementNote.OneSided, [Be]));
        Assert.Equal("Steht nur in Quellen des Bundes.", ValueText.OneSidedNote(Texts, StatementNote.OneSided, [Ch]));
        Assert.Null(ValueText.OneSidedNote(Texts, StatementNote.Only, [Ch]));
    }

    [Fact]
    public void Messages_name_one_side_only_when_they_concern_one()
    {
        var text = new ResolvedText([TextSegment.Literal("Prüfe den Beleg.")]);

        Assert.Equal("Prüfe den Beleg.", ValueText.Message(Texts, new MessageView("pruefen", [], text)));
        Assert.Equal("Bund: Prüfe den Beleg.", ValueText.Message(Texts, new MessageView("pruefen", [Ch], text)));
    }

    /// <summary>Tipps nennen die Person nur, wenn es zwei gibt, in der Auswertung und in der Checkliste (Tasks 4.1b und 4.2).</summary>
    [Fact]
    public void Tips_name_the_person_only_when_there_are_two()
    {
        var tip = new TipView(Scope.Person(2), new ResolvedText([TextSegment.Literal("Zahle früher ein.")]));

        Assert.Equal("Zahle früher ein.", ValueText.Tip(Texts, tip, labelsPersons: false));
        Assert.Equal("Person 2: Zahle früher ein.", ValueText.Tip(Texts, tip, labelsPersons: true));
    }

    [Fact]
    public void Columns_groups_and_statuses_have_their_texts()
    {
        Assert.Equal("Kanton", ValueText.Column(Texts, [Be]));
        Assert.Equal("Bund", ValueText.Column(Texts, [Ch]));
        Assert.Equal("Kanton und Bund", ValueText.Column(Texts, [Be, Ch]));

        Assert.Equal(
            ["Wahrscheinlich möglich", "Bitte prüfen", "Erhältst du automatisch", "Tipp fürs nächste Jahr"],
            Enum.GetValues<ResultGroup>().Select(group => ValueText.GroupTitle(Texts, group)));
        Assert.All(Enum.GetValues<ResultGroup>(), group => Assert.NotEqual(ValueText.GroupTitle(Texts, group), ValueText.GroupText(Texts, group)));
        Assert.Equal(
            ["Wahrscheinlich möglich", "Bitte prüfen", "Automatisch", "Nicht erfüllt"],
            new[] { Applicability.Likely, Applicability.NeedsCheck, Applicability.Automatic, Applicability.NotApplicable }.Select(status => ValueText.Status(Texts, status)));
    }

    /// <summary>Jede Angabe, die eine Regel als fehlend melden kann, hat eine kurze Bezeichnung (Task 6.4d).</summary>
    [Fact]
    public void Every_missing_answer_has_a_short_name()
    {
        Assert.All(PendingAmount.Fields, field => Assert.False(string.IsNullOrWhiteSpace(ValueText.Missing(Texts, field)), field));
        Assert.Null(ValueText.Missing(Texts, "household.children"));
        Assert.Equal(PendingAmount.Fields.Count, PendingAmount.Fields.Distinct(StringComparer.Ordinal).Count());
    }
}
