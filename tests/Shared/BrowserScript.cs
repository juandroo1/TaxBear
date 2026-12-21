using System.Text.Encodings.Web;
using System.Text.Json;

namespace TaxBear.Tests.Shared;

/// <summary>
/// Drehbuch für die E2E-Tests (Task 001/4.3; Plan 001, Entscheidungsprotokoll vom 2026-12-14): Die bUnit-Tests spielen ein
/// Fallbeispiel über die Bedienelemente durch und halten je Karte ihre Schritte fest, je Schritt die Stelle oben in der
/// Karte, z. B. «Haushalt, Frage 2 von 4», und die Klicks bzw. Eingaben (Plan 002, Entscheidungsprotokoll vom 2026-12-21);
/// am Schluss die Auswertung. Die E2E-Tests spielen es im Browser ab. Wird als Datei in die Testprojekte verlinkt.
/// </summary>
/// <param name="Case">Das Fallbeispiel in <c>tests/cases/&lt;jahr&gt;</c>.</param>
/// <param name="TaxYear">Das Steuerjahr, das die Person auf der Karte zum Steuerjahr wählt.</param>
/// <param name="TestValues">Die eindeutigen Testwerte, die das Drehbuch statt der Beträge des Falls eingibt; ohne Beträge leer.</param>
/// <param name="Cards">Die Karten in ihrer Reihenfolge, zuerst die Karte zum Steuerjahr.</param>
/// <param name="Evaluation">Die Auswertung, je Abzug bzw. Tippkarte eine Zeile (<see cref="Line"/>).</param>
internal sealed record BrowserScript(
    string Case,
    int TaxYear,
    IReadOnlyList<decimal> TestValues,
    IReadOnlyList<ScriptCard> Cards,
    IReadOnlyList<string> Evaluation)
{
    /// <summary>Wo die Drehbücher liegen, relativ zum Repository.</summary>
    public const string Folder = "tests/TaxBear.E2E/Data/drehbuecher";

    /// <summary>Die Stelle der Karte zum Steuerjahr; es gibt sie nur, wenn mehrere Steuerjahre angeboten werden.</summary>
    public const string TaxYearKey = "steuerjahr";

    /// <summary>
    /// Was eine Zeile der Auswertung nennt, in der Reihenfolge der Seite: Titel und Vermerke der Karte, je Bezug die
    /// Bezeichnung, die Spalten mit Status und Beträgen, offene Punkte und Antworten, Tipps und Quellen.
    /// </summary>
    public const string EvaluationSelector =
        "h4, .result-note, .result-scope h5, .result-row-label, .result-cell-head, .result-status, .result-cell dt, "
        + ".result-cell dd, .open-points li, .open-answer > span, .tip-list li, .source-list a";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Pfad eines Drehbuchs, z. B. <c>persona-1-nina-2026</c>.</summary>
    public static string PathOf(string name) => RepositoryLayout.PathOf($"{Folder}/{name}.json");

    public static BrowserScript Read(string name)
    {
        var path = PathOf(name);
        return JsonSerializer.Deserialize<BrowserScript>(File.ReadAllText(path), Json)
            ?? throw new InvalidOperationException($"{path} enthält kein Drehbuch.");
    }

    /// <summary>Eine Zeile der Auswertung: die Gruppe und die Texte der Karte, z. B. «Wahrscheinlich möglich › Übrige Berufskosten | … | Kanton | …».</summary>
    public static string Line(string group, IEnumerable<string> texts) => $"{group} › {string.Join(" | ", texts)}";

    public string ToJson() => JsonSerializer.Serialize(this, Json) + "\n";
}

/// <summary>Eine Karte: ihr Schlüssel, z. B. <c>erwerb@person:1</c>, und ihre Schritte in ihrer Reihenfolge.</summary>
internal sealed record ScriptCard(string Key, IReadOnlyList<ScriptStep> Steps);

/// <summary>
/// Ein Schritt: sein Schlüssel, z. B. <c>erwerb@person:1#nettolohn</c>, die Stelle oben in der Karte, z. B. «Erwerb und
/// Pensionskasse, Frage 1 von 8», und die Klicks bzw. Eingaben darauf.
/// </summary>
internal sealed record ScriptStep(string Key, string Position, IReadOnlyList<string> Actions);

/// <summary>
/// Eine Aktion in einem Schritt als Text: <c>check &lt;id&gt;</c> kreuzt ein Kästchen oder Optionsfeld an, <c>fill &lt;id&gt;
/// &lt;text&gt;</c> tippt den Text in ein Eingabefeld.
/// </summary>
internal static class ScriptAction
{
    public const string CheckVerb = "check";
    public const string FillVerb = "fill";

    public static string Check(string id) => $"{CheckVerb} {id}";

    public static string Fill(string id, string text) => $"{FillVerb} {id} {text}";

    public static (string Verb, string Id, string? Text) Parse(string action)
    {
        var parts = action.Split(' ', 3);
        return parts switch
        {
            [CheckVerb, var id] => (CheckVerb, id, null),
            [FillVerb, var id, var text] => (FillVerb, id, text),
            _ => throw new FormatException($"Unbekannte Aktion im Drehbuch: «{action}»."),
        };
    }
}
