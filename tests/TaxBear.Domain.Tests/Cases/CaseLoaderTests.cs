using TaxBear.Domain.Answers;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Format der Fallbeispiele (plan.md, Abschnitt 4), am Testkatalog 2099.</summary>
public sealed class CaseLoaderTests : IDisposable
{
    /// <summary>Selbständige Person mit der Testcheckliste, die es nur beim Kanton gibt.</summary>
    private const string Checklist =
        """
        title: "Selbständig"
        profile:
          persons:
            - employment: [self_employed_main]
        expected:
          test-checkliste:
            reason: "Selbständiger Haupterwerb."
            sources: [{ source: be-test-merkblatt, locator: "Ziffer 13" }]
            lines:
              - { jurisdiction: be, tax_kind: income, scope: "person:1", status: likely }
              - { jurisdiction: ch, tax_kind: income, scope: "person:1", status: not_offered }
        """;

    /// <summary>Wie <see cref="CaseWorkspace.NotEmployed"/>, mit dem Tipp des Testabzugs.</summary>
    private const string NotEmployedWithTip = CaseWorkspace.NotEmployed + "\n    tips:\n      - { scope: \"person:1\", tip: frueher_einzahlen }";

    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    [Fact]
    public void Case_is_read_completely()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed);

        var file = Assert.Single(workspace.LoadValid().Cases);

        Assert.Equal(("angestellt", 2099, "Angestellt"), (file.Name, file.TaxYear, file.Title));
        Assert.Equal(Answer.Of(MaritalStatus.Single), file.Profile.MaritalStatus);
        Assert.Equal(Answer.Of(Employment.EmployedMain), Assert.Single(file.Profile.Persons).Employment);
        var rule = Assert.Single(file.Expected).Value;
        Assert.Equal("Unselbständiger Haupterwerb.", rule.Reason);
        Assert.Equal([new CaseSource("be-test-merkblatt", "Ziffer 10"), new CaseSource("ch-test-kreisschreiben", "Ziffer 30")], rule.Sources);
        Assert.Equal(
            [
                new ExpectedLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, 1000m, null),
                new ExpectedLine(JurisdictionId.Be, TaxKind.Wealth, Scope.Person(1), Applicability.Likely, 1000m, null),
                new ExpectedLine(JurisdictionId.Ch, TaxKind.Income, Scope.Person(1), Applicability.Automatic, 0.7m, null),
            ],
            rule.Lines);
        Assert.Empty(rule.Tips);
    }

    /// <summary>Ein Bezug wie person:1 ist in YAML 1.2 auch ohne Anführungszeichen ein Text.</summary>
    [Fact]
    public void Scope_needs_no_quotes()
    {
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed.Replace("scope: \"person:1\"", "scope: person:1", StringComparison.Ordinal));

        var rule = Assert.Single(Assert.Single(workspace.LoadValid().Cases).Expected).Value;

        Assert.All(rule.Lines, line => Assert.Equal(Scope.Person(1), line.Scope));
    }

    [Fact]
    public void Pending_rules_are_read()
    {
        workspace.Write(CaseLoader.PendingFile, "rules: [testabzug, test-checkliste]");

        Assert.Equal(["testabzug", "test-checkliste"], workspace.LoadValid().Pending);
    }

    [Theory]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  hobby: true\n", "angestellt.yaml:6:3: Das Feld «household.hobby» gibt es im Antwortmodell nicht.")]
    [InlineData("marital_status: single", "marital_status: verheiratet", "angestellt.yaml:5:3: «household.marital_status» erwartet einen der Werte single, married, separated, divorced, widowed oder unknown.")]
    [InlineData("employment: [employed_main]", "employment: [employed_main, employed_main]", "«person.employment» erwartet eine Liste mit mindestens 1 Wert, ohne Wiederholungen")]
    [InlineData("employment: [employed_main]", "employment: []", "«person.employment» erwartet eine Liste mit mindestens 1 Wert")]
    [InlineData("employment: [employed_main]", "employment: ~", "Der Wert von «person.employment» ist leer.")]
    [InlineData("  persons:\n    - employment: [employed_main]\n", "", "Das Feld «household.persons» braucht mindestens 1 Eintrag.")]
    [InlineData("    - employment: [employed_main]\n", "    - employment: [employed_main]\n    - {}\n    - {}\n", "«household.persons» hat höchstens 2 Einträge.")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children: unknown\n", "Eine Liste kennt kein «unknown»; ohne Einträge ist «household.children» leer.")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - age: 5\n", "Das Feld «child.age» wird aus child.birth_year berechnet und steht nicht im Profil.")]
    [InlineData("  marital_status: single\n", "  marital_status: single\n  children:\n    - birth_year: 2010.5\n", "«child.birth_year» erwartet ein Jahr als ganze Zahl ab 1900 oder unknown.")]
    [InlineData("  testabzug:\n", "  fehlt:\n", "Den Abzug «fehlt» gibt es in deductions.yaml 2099 nicht.")]
    [InlineData("source: be-test-merkblatt", "source: be-fehlt", "Die Quelle «be-fehlt» steht nicht im Register 2099 (sources.yaml).")]
    [InlineData("      - { source: be-test-merkblatt, locator: \"Ziffer 10\" }\n      - { source: ch-test-kreisschreiben, locator: \"Ziffer 30\" }\n", "      []\n", "Jede Erwartung nennt mindestens eine Quelle mit Fundstelle (sources).")]
    [InlineData("locator: \"Ziffer 10\"", "locator: \" \"", "Das Pflichtfeld «locator» fehlt oder ist kein Text.")]
    [InlineData("    reason: \"Unselbständiger Haupterwerb.\"\n", "", "Das Pflichtfeld «reason» fehlt oder ist kein Text.")]
    [InlineData("title: \"Angestellt\"", "titel: \"Angestellt\"", "Das Feld «titel» ist hier nicht vorgesehen.")]
    [InlineData("jurisdiction: be, tax_kind: income", "jurisdiction: zh, tax_kind: income", "Die Steuerhoheit «zh» fehlt in catalog.yaml.")]
    [InlineData("jurisdiction: ch, tax_kind: income", "jurisdiction: ch, tax_kind: wealth", "Die Steuerart «wealth» gibt es bei ch nicht.")]
    [InlineData("tax_kind: income, scope: \"person:1\", status: likely", "tax_kind: income, scope: \"person:2\", status: likely", "Den Bezug person:2 gibt es im Profil nicht.")]
    [InlineData("tax_kind: income, scope: \"person:1\", status: likely", "tax_kind: income, scope: \"person:0\", status: likely", "«person:0» ist kein Bezug")]
    [InlineData("tax_kind: income, scope: \"person:1\", status: likely", "tax_kind: income, scope: \"person:1\", status: automatic", "«automatic» nur, wenn deductions.yaml den Abzug «testabzug» bei be mit automatic: true führt.")]
    [InlineData("status: automatic, limit: 0.7", "status: not_offered, limit: 0.7", "«not_offered» passt nicht: Den Abzug «testabzug» gibt es nach deductions.yaml bei ch für income.")]
    [InlineData("status: automatic", "status: maybe", "Den Status «maybe» gibt es nicht. Erlaubt: likely, needs_check, automatic, not_applicable, not_offered.")]
    [InlineData("status: automatic, limit: 0.7", "status: automatic, limit: -1", "«limit» ist ein Betrag in CHF, nicht negativ")]
    [InlineData("status: automatic, limit: 0.7", "status: automatic, amount: 0.7", "Das Feld «amount» ist hier nicht vorgesehen.")]
    [InlineData("tax_kind: wealth, scope: \"person:1\"", "tax_kind: income, scope: \"person:1\"", "Die Zeile be income person:1 kommt mehrfach vor.")]
    [InlineData("    lines:\n", "    zeilen:\n", "Das Pflichtfeld «lines» fehlt")]
    [InlineData("title: \"Angestellt\"", "title: [Angestellt", "angestellt.yaml:")]
    public void Invalid_case_is_reported(string old, string replacement, string message)
    {
        Assert.Contains(old, CaseWorkspace.Employed, StringComparison.Ordinal);
        workspace.Write("angestellt.yaml", CaseWorkspace.Employed.Replace(old, replacement, StringComparison.Ordinal));

        var set = workspace.Load();

        Assert.Empty(set.Cases);
        Assert.Contains(set.Issues, issue => issue.Contains(message, StringComparison.Ordinal));
    }

    /// <summary>Erwartete Tipps nennen Bezug und Schlüssel beim Abzug unter tips (Entscheidungsprotokoll vom 2026-12-14, Task 4.1b).</summary>
    [Fact]
    public void Expected_tips_are_read()
    {
        workspace.Write("nicht-erwerbstaetig.yaml", NotEmployedWithTip);

        var rule = Assert.Single(Assert.Single(workspace.LoadValid().Cases).Expected).Value;

        Assert.Equal([new ExpectedTip(Scope.Person(1), "frueher_einzahlen")], rule.Tips);
    }

    [Theory]
    [InlineData("tip: frueher_einzahlen", "tip: fehlt", "nicht-erwerbstaetig.yaml:12:30: Den Tipp «fehlt» gibt es beim Abzug «testabzug» unter tips nicht.")]
    [InlineData("tip: frueher_einzahlen", "tip: bitte_pruefen", "Den Tipp «bitte_pruefen» gibt es beim Abzug «testabzug» unter tips nicht.")]
    [InlineData("scope: \"person:1\", tip", "scope: \"person:2\", tip", "Den Bezug person:2 gibt es im Profil nicht.")]
    [InlineData("scope: \"person:1\", tip", "scope: \"kind:1\", tip", "«kind:1» ist kein Bezug")]
    [InlineData("{ scope: \"person:1\", tip: frueher_einzahlen }", "{ scope: \"person:1\", tip: frueher_einzahlen, jurisdiction: be }", "Das Feld «jurisdiction» ist hier nicht vorgesehen.")]
    [InlineData("{ scope: \"person:1\", tip: frueher_einzahlen }", "{ scope: \"person:1\" }", "Das Pflichtfeld «tip» fehlt oder ist kein Text.")]
    [InlineData("{ scope: \"person:1\", tip: frueher_einzahlen }", "{ scope: \"person:1\", tip: frueher_einzahlen }\n      - { scope: \"person:1\", tip: frueher_einzahlen }", "Der Tipp person:1 «frueher_einzahlen» kommt mehrfach vor.")]
    [InlineData("    tips:\n      - { scope: \"person:1\", tip: frueher_einzahlen }", "    tips: frueher_einzahlen", "«tips» ist eine Liste von Tipps mit scope und tip; ohne Tipps fehlt das Feld.")]
    [InlineData("      - { scope: \"person:1\", tip: frueher_einzahlen }", "      - frueher_einzahlen", "Ein Tipp ist ein Objekt mit scope und tip.")]
    public void Invalid_tip_is_reported(string old, string replacement, string message)
    {
        Assert.Contains(old, NotEmployedWithTip, StringComparison.Ordinal);
        workspace.Write("nicht-erwerbstaetig.yaml", NotEmployedWithTip.Replace(old, replacement, StringComparison.Ordinal));

        var set = workspace.Load();

        Assert.Empty(set.Cases);
        Assert.Contains(set.Issues, issue => issue.Contains(message, StringComparison.Ordinal));
    }

    /// <summary>Die Testcheckliste gibt es nur beim Kanton und nur für die Einkommenssteuer.</summary>
    [Fact]
    public void Lines_follow_the_offer_in_deductions_yaml()
    {
        workspace.Write("checkliste.yaml", Checklist);

        var rule = Assert.Single(Assert.Single(workspace.LoadValid().Cases).Expected).Value;

        Assert.Equal(
            [
                new ExpectedLine(JurisdictionId.Be, TaxKind.Income, Scope.Person(1), Applicability.Likely, null, null),
                new ExpectedLine(JurisdictionId.Ch, TaxKind.Income, Scope.Person(1), Applicability.NotOffered, null, null),
            ],
            rule.Lines);
    }

    [Theory]
    [InlineData("jurisdiction: ch, tax_kind: income, scope: \"person:1\", status: not_offered", "jurisdiction: ch, tax_kind: income, scope: \"person:1\", status: likely", "checkliste.yaml:11:66: Den Abzug «test-checkliste» gibt es nach deductions.yaml bei ch nicht; erwartet not_offered oder keine Zeile.")]
    [InlineData("jurisdiction: ch, tax_kind: income, scope: \"person:1\", status: not_offered", "jurisdiction: ch, tax_kind: income, scope: \"person:1\", status: not_applicable", "Den Abzug «test-checkliste» gibt es nach deductions.yaml bei ch nicht; erwartet not_offered oder keine Zeile.")]
    [InlineData("jurisdiction: be, tax_kind: income, scope: \"person:1\", status: likely", "jurisdiction: be, tax_kind: wealth, scope: \"person:1\", status: likely", "checkliste.yaml:10:29: Den Abzug «test-checkliste» gibt es nach deductions.yaml bei be nur für income; die Zeile für wealth entfällt.")]
    [InlineData("jurisdiction: be, tax_kind: income, scope: \"person:1\", status: likely", "jurisdiction: be, tax_kind: wealth, scope: \"person:1\", status: not_offered", "Den Abzug «test-checkliste» gibt es nach deductions.yaml bei be nur für income; die Zeile für wealth entfällt.")]
    public void Lines_outside_the_offer_are_reported(string old, string replacement, string message)
    {
        Assert.Contains(old, Checklist, StringComparison.Ordinal);
        workspace.Write("checkliste.yaml", Checklist.Replace(old, replacement, StringComparison.Ordinal));

        var set = workspace.Load();

        Assert.Empty(set.Cases);
        Assert.Contains(set.Issues, issue => issue.Contains(message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("rules: [testabzug, testabzug]", "«testabzug» kommt mehrfach vor.")]
    [InlineData("rules: [Testabzug]", "Erwartet die ID eines Abzugs, z. B. fahrkosten.")]
    [InlineData("regeln: []", "Die Liste hat nur das Feld «rules»")]
    public void Invalid_pending_list_is_reported(string content, string message)
    {
        workspace.Write(CaseLoader.PendingFile, content);

        Assert.Contains(workspace.Load().Issues, issue => issue.Contains(message, StringComparison.Ordinal));
    }

    [Fact]
    public void Pending_list_is_required()
    {
        File.Delete(Path.Combine(workspace.CasesDirectory, CaseLoader.PendingFile));

        Assert.Contains(workspace.Load().Issues, issue => issue.EndsWith($"{CaseLoader.PendingFile} fehlt; ohne offene Regeln steht dort «rules: []».", StringComparison.Ordinal));
    }

    [Fact]
    public void Exceptions_are_read()
    {
        workspace.Write(CaseLoader.ExceptionsFile, CaseWorkspace.Exceptions);

        var exceptions = workspace.LoadValid().Exceptions;

        Assert.Equal(["testabzug, be nicht erfüllt", "testabzug, ch nicht erfüllt"], exceptions.Select(exception => exception.Key));
        var first = exceptions[0];
        Assert.Equal("Erfundene Ausnahme für die Tests.", first.Reason);
        Assert.Equal([new CaseSource("be-test-merkblatt", "Ziffer 10")], first.Sources);
    }

    [Fact]
    public void Exceptions_file_is_optional() => Assert.Empty(workspace.LoadValid().Exceptions);

    [Theory]
    [InlineData("    jurisdiction: ch\n", "    jurisdiction: be\n", "coverage-exceptions.yaml:8:5: Die Ausnahme «testabzug, be nicht erfüllt» kommt mehrfach vor.")]
    [InlineData("    jurisdiction: ch\n", "    jurisdiction: zh\n", "Die Steuerhoheit «zh» fehlt in catalog.yaml.")]
    [InlineData("source: ch-test-kreisschreiben", "source: ch-test-unbekannt", "Die Quelle «ch-test-unbekannt» steht nicht im Register 2099 (sources.yaml).")]
    [InlineData("    side: not_fulfilled\n    reason: \"Erfundene Ausnahme für die Tests.\"\n    sources:\n      - { source: ch", "    side: never\n    reason: \"Erfundene Ausnahme für die Tests.\"\n    sources:\n      - { source: ch", "Die Seite «never» gibt es nicht. Erlaubt: fulfilled, not_fulfilled.")]
    [InlineData("  - rule: testabzug\n    jurisdiction: ch", "  - rule: Testabzug\n    jurisdiction: ch", "Erwartet die ID eines Abzugs, z. B. versicherungsabzug.")]
    [InlineData("    reason: \"Erfundene Ausnahme für die Tests.\"\n    sources:\n      - { source: ch", "    sources:\n      - { source: ch", "Das Pflichtfeld «reason» fehlt oder ist kein Text.")]
    [InlineData("    sources:\n      - { source: ch-test-kreisschreiben, locator: \"Ziffer 30\" }\n", "    sources: []\n", "Jede Ausnahme nennt mindestens eine Quelle mit Fundstelle (sources).")]
    [InlineData("exceptions:", "ausnahmen:", "Die Datei hat nur das Feld «exceptions»")]
    public void Invalid_exceptions_are_reported(string old, string replacement, string message)
    {
        Assert.Contains(old, CaseWorkspace.Exceptions.ReplaceLineEndings("\n") + "\n", StringComparison.Ordinal);
        workspace.Write(CaseLoader.ExceptionsFile, (CaseWorkspace.Exceptions.ReplaceLineEndings("\n") + "\n").Replace(old, replacement, StringComparison.Ordinal));

        var set = workspace.Load();

        Assert.Contains(set.Issues, issue => issue.Contains(message, StringComparison.Ordinal));
    }

    [Fact]
    public void Only_yaml_files_are_cases()
    {
        workspace.Write("angestellt.yml", CaseWorkspace.Employed);

        Assert.Contains(workspace.Load().Issues, issue => issue.EndsWith("angestellt.yml: Im Ordner der Fallbeispiele stehen nur YAML-Dateien mit der Endung .yaml.", StringComparison.Ordinal));
    }
}
