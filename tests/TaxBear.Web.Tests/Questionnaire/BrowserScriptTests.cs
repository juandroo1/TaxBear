using System.Globalization;

using Bunit;

using TaxBear.Domain.Answers;
using TaxBear.Tests.Shared;
using TaxBear.Web.Client.Pages;
using TaxBear.Web.Client.Questionnaire;

namespace TaxBear.Web.Tests.Questionnaire;

/// <summary>
/// Die Drehbücher der E2E-Tests (Task 4.3; plan.md, Entscheidungsprotokoll vom 2026-12-14): Der Treiber spielt den
/// Referenzfall und die Personas 1 bis 4 ohne Beträge durch (AK-2.4), für den Datenschutztest Persona 2 mit eindeutigen
/// Testwerten statt der Beträge. Passt ein Drehbuch nicht mehr zum Fragebogen, legt der Test die neue Fassung zum Kopieren
/// ab, wie beim gespeicherten Stand des Referenzfalls (<see cref="Evaluation.EvaluationPageTests"/>).
/// </summary>
public sealed class BrowserScriptTests : QuestionnaireTestContext
{
    private const int TaxYear = RepositoryCatalogs.TaxYear;
    private const string PrivacyScript = "datenschutz";
    private const string PrivacyCase = "persona-2-marco-lea";

    public static TheoryData<string> Scripts =>
        ["referenzfall", "persona-1-nina", "persona-2-marco-lea", "persona-3-sara", "persona-4-luca", PrivacyScript];

    [Theory]
    [MemberData(nameof(Scripts))]
    public void Browser_script_is_up_to_date(string name)
    {
        var privacy = name == PrivacyScript;
        var testValues = privacy ? UniqueAmounts() : [];
        var queue = new Queue<decimal>(testValues);
        Server.Serve(includesUnverified: true, [.. RepositoryCatalogs.All]);
        Stored(null);
        var page = Open();
        var cards = new List<ScriptCard>();
        var caseName = privacy ? PrivacyCase : name;
        var driver = new QuestionnaireDriver(page, State, RepositoryCatalogs.Of(TaxYear))
        {
            WithAmounts = privacy,
            TestAmounts = privacy ? queue : null,
            Script = cards,
        };

        driver.Complete(RepositoryCatalogs.CaseProfile(TaxYear, caseName));

        Assert.Equal(QuestionnaireStep.OverviewKey, State.Position);
        var used = testValues.Take(testValues.Count - queue.Count).ToList();
        Assert.True(!privacy || used.Count > 0, $"{caseName} gibt keinen Betrag ein; der Datenschutztest hätte keine Testwerte.");
        var expected = new BrowserScript(caseName, TaxYear, used, cards, Evaluation(page)).ToJson();
        var file = string.Create(CultureInfo.InvariantCulture, $"{name}-{TaxYear}");
        var path = BrowserScript.PathOf(file);
        var actual = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : string.Empty;
        if (actual != expected)
        {
            var generated = Path.Combine(AppContext.BaseDirectory, $"{file}.json");
            File.WriteAllText(generated, expected);
            Assert.Fail($"{BrowserScript.Folder}/{file}.json passt nicht zum Fragebogen. Die neue Fassung liegt in {generated}; kopiere sie nach {BrowserScript.Folder}.");
        }
    }

    /// <summary>
    /// Eindeutige Testwerte: sechsstellige Beträge, deren Ziffern in keinem Katalog vorkommen, auch nicht mit Apostroph
    /// geschrieben. So kann ein Testwert im Verkehr des Browsers nur aus den Antworten stammen.
    /// </summary>
    private static List<decimal> UniqueAmounts()
    {
        var catalogs = string.Concat(RepositoryCatalogs.All.Select(RepositoryCatalogs.Json));
        var values = new List<decimal>();
        for (var candidate = 913_579m; values.Count < 40; candidate += 1_973m)
        {
            var digits = candidate.ToString("0", CultureInfo.InvariantCulture);
            if (!catalogs.Contains(digits, StringComparison.Ordinal)
                && !catalogs.Contains(NumberText.Format(candidate, FieldKind.Amount), StringComparison.Ordinal))
            {
                values.Add(candidate);
            }
        }

        return values;
    }

    /// <summary>Die Auswertung auf der Seite, je Abzug bzw. Tippkarte eine Zeile, wie die E2E-Tests sie im Browser lesen.</summary>
    private static List<string> Evaluation(IRenderedComponent<Fragebogen> page) =>
    [
        .. page.FindAll(".result-group").SelectMany(group =>
        {
            var title = group.QuerySelector("h3")!.TextContent.Trim();
            return group.QuerySelectorAll(".result-card").Select(card =>
                BrowserScript.Line(title, card.QuerySelectorAll(BrowserScript.EvaluationSelector).Select(element => element.TextContent.Trim())));
        }),
    ];
}
