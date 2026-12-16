using System.Globalization;

namespace TaxBear.Tests.Shared;

/// <summary>
/// Gültiger Katalog für das erfundene Steuerjahr 2099 in einem temporären Ordner. Quellen, Werte und Texte sind erfunden
/// und keine Steuerdaten; sie dienen nur den Tests des Katalogformats (Task 1.5) und der Infrastruktur für Regeln
/// (Task 2.1). Jede Datei nutzt möglichst alle Felder ihres Schemas, damit Schema und Modell zusammen geprüft werden.
/// </summary>
internal sealed class CatalogFixture : IDisposable
{
    public const int Year = 2099;

    /// <summary>Heute für die Tests: nach allen Abrufdaten der erfundenen Quellen.</summary>
    public static readonly DateOnly Today = new(2099, 6, 30);

    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["catalog.yaml"] =
            """
            tax_year: 2099
            status: draft
            taxpayer_kind: natural_person
            jurisdictions:
              be:
                tax_kinds: [income, wealth]
              ch:
                tax_kinds: [income]
            """,
        ["sources.yaml"] =
            """
            tax_year: 2099
            sources:
              - id: be-test-wegleitung
                title: "Testwegleitung"
                publisher: "Testverwaltung"
                jurisdictions: [be, ch]
                kind: wegleitung
                version: "Ausgabe 2098"
                url: https://example.invalid/wegleitung.pdf
                retrieved: 2099-01-15
                media_type: application/pdf
                size: 1000
                sha256: "1111111111111111111111111111111111111111111111111111111111111111"
                archive_file: be-test-wegleitung.pdf
                archive_url: https://web.archive.org/web/20990115120000/https://example.invalid/wegleitung.pdf
                topics: [abzuege]
              - id: be-test-merkblatt
                title: "Testmerkblatt"
                publisher: "Testverwaltung"
                jurisdictions: [be]
                kind: merkblatt
                version: "Fassung 2099"
                url: https://example.invalid/merkblatt.html
                retrieved: 2099-02-01
                media_type: text/html
                size: 2000
                sha256: "2222222222222222222222222222222222222222222222222222222222222222"
                archive_file: be-test-merkblatt.html
                archive_url: null
                archive_note: "Kein Snapshot des Merkblatts, erfunden für den Test."
                topics: [abzuege, test-thema]
                note: "Erfundene Quelle."
              - id: ch-test-kreisschreiben
                title: "Testkreisschreiben"
                publisher: "Testamt"
                jurisdictions: [ch]
                kind: kreisschreiben
                version: "Nr. 99"
                url: https://example.invalid/kreisschreiben.pdf
                retrieved: 2098-12-20
                media_type: application/pdf
                size: 3000
                sha256: "3333333333333333333333333333333333333333333333333333333333333333"
                archive_file: ch-test-kreisschreiben.pdf
                archive_url: null
                archive_note: "Kein Snapshot des Kreisschreibens, erfunden für den Test."
                topics: [abzuege]
              - id: be-test-taxme
                title: "Testanwendung"
                publisher: "Testverwaltung"
                jurisdictions: [be, ch]
                kind: anwendung
                version: "Testversion 2098"
                url: https://example.invalid/taxme/demo.jsf
                retrieved: 2099-01-20
                media_type: application/zip
                size: 6000
                sha256: "7777777777777777777777777777777777777777777777777777777777777777"
                archive_file: be-test-taxme.zip
                archive_url: null
                archive_note: "Bildschirmfotos einer erfundenen Anwendung für den Test."
                topics: [abzuege]
            """,
        ["parameters.be.yaml"] =
            """
            parameters:
              - key: testabzug.max
                kind: cap
                unit: CHF
                scope: person
                value: 1000
                source: be-test-merkblatt
                locator: "Ziffer 1"
                note: "Erfundener Wert."
                verified: null
              - key: testabzug.stichtag
                kind: date
                unit: month_day
                scope: household
                value: "--03-31"
                source: be-test-wegleitung
                locator: "S. 2"
                verified: null
              - key: testabzug.alter
                kind: age_limit
                unit: years
                scope: child
                value: null
                source: be-test-merkblatt
                locator: "Ziffer 2"
                verified: null
              - key: testabzug.anzahl
                kind: count
                unit: count
                scope: household
                value: 3
                source: be-test-merkblatt
                locator: "Ziffer 3"
                verified: null
            """,
        ["parameters.ch.yaml"] =
            """
            parameters:
              - key: testabzug.max
                kind: cap
                unit: CHF
                scope: person
                value: 0.7
                source: ch-test-kreisschreiben
                locator: "Ziffer 3"
                verified: null
            """,
        ["deductions.yaml"] =
            """
            deductions:
              - id: testabzug
                type: deduction
                title: { de: "Testabzug", fr: "Déduction test" }
                summary: { de: "Erfundener Abzug." }
                scope: person
                jurisdictions:
                  be:
                    tax_kinds: [income, wealth]
                    automatic: false
                    parameters: [testabzug.max, testabzug.stichtag]
                    sources:
                      - { source: be-test-merkblatt, locator: "Ziffer 10" }
                  ch:
                    tax_kinds: [income]
                    automatic: true
                    parameters: [testabzug.max]
                    sources:
                      - { source: ch-test-kreisschreiben, locator: "Ziffer 30" }
                location:
                  section: { de: "Abzüge > Testabzug" }
                  form_field: { de: "Formular 9, Ziffer 9.9" }
                  guide_year: 2098
                  source: be-test-wegleitung
                  locator: "S. 20"
                taxme:
                  path: { de: "Abzüge > Testseite" }
                  detail: { de: "Abschnitt «Testabschnitt»" }
                  taxme_year: 2098
                  source: be-test-taxme
                  locator: "Seite «Testabzug»"
                assessment_item: { value: "9.9", source: be-test-wegleitung, locator: "S. 21" }
                conditions:
                  - text: { de: "Erfundene Bedingung für beide, beim Kanton bis {be:testabzug.max}." }
                    sources:
                      - { source: be-test-merkblatt, locator: "Ziffer 11" }
                      - { source: ch-test-kreisschreiben, locator: "Ziffer 31" }
                  - text: { de: "Erfundene Bedingung nur Kanton." }
                    jurisdictions: [be]
                    comparison: one_sided
                    sources:
                      - { source: be-test-merkblatt, locator: "Ziffer 12" }
                documents:
                  - text: { de: "Erfundener Beleg." }
                    sources:
                      - { source: be-test-wegleitung, locator: "S. 22" }
                messages:
                  bitte_pruefen: { de: "Erfundener Hinweis." }
                calculations:
                  summe: { de: "Erfundene Summe {betrag}, höchstens {hoechstbetrag}.", fr: "Somme inventée {betrag}, au plus {hoechstbetrag}." }
                tips:
                  frueher_einzahlen:
                    text: { de: "Erfundener Tipp." }
                    sources:
                      - { source: be-test-merkblatt, locator: "Ziffer 16" }
                      - { source: ch-test-kreisschreiben, locator: "Ziffer 32" }
                note: "Erfundener Abzug für die Tests."
                verified: null
              - id: test-checkliste
                type: checklist
                title: { de: "Testcheckliste" }
                summary: { de: "Erfundene Checkliste." }
                scope: person
                jurisdictions:
                  be:
                    tax_kinds: [income]
                    automatic: false
                    sources:
                      - { source: be-test-wegleitung, locator: "S. 23" }
                items:
                  - id: posten-a
                    title: { de: "Posten A" }
                    text: { de: "Erfundener Posten." }
                    jurisdictions: [be]
                    sources:
                      - { source: be-test-merkblatt, locator: "Ziffer 13" }
                    details:
                      - text: { de: "Erfundene Einzelangabe zum Posten." }
                        sources:
                          - { source: be-test-merkblatt, locator: "Ziffer 15" }
                    documents:
                      - text: { de: "Erfundener Beleg zum Posten." }
                        sources:
                          - { source: be-test-wegleitung, locator: "S. 24" }
                verified: null
            """,
        ["questions.yaml"] =
            """
            cards:
              - id: einstieg
                title: { de: "Einstieg" }
              - id: personen
                title: { de: "Personen" }
              - id: kinder
                title: { de: "Kinder" }
              - id: abschluss
                title: { de: "Abschluss" }
            questions:
              - id: zivilstand
                card: einstieg
                type: choice
                text: { de: "Zivilstand?" }
                help: { de: "Erfundene Hilfe." }
                target: household.marital_status
                options:
                  - { value: single, text: { de: "ledig" } }
                  - { value: married, text: { de: "verheiratet" } }
                allow_unknown: false
              - id: erwerb
                card: personen
                type: multi_choice
                text: { de: "Erwerb?" }
                target: person.employment
                repeat: person
                options:
                  - { value: employed_main, text: { de: "angestellt" } }
                  - { value: self_employed_main, text: { de: "selbständig" } }
              - id: kinder
                card: einstieg
                type: list
                text: { de: "Kinder?" }
                target: household.children
              - id: kind-jahrgang
                card: kinder
                type: year
                text: { de: "Jahrgang?" }
                target: child.birth_year
                repeat: child
                input: { min: 1900, max: 2099 }
                allow_unknown: true
                show_if: { exists: { field: household.children } }
              - id: quellensteuer
                card: abschluss
                type: yes_no
                text: { de: "Quellensteuer?" }
                target: household.withholding_tax
                show_if:
                  and:
                    - any: { list: household.children, where: { greater_than: { field: child.age, param: "be:testabzug.alter" } } }
                    - not: { any: { list: household.children, where: { less_than: { field: child.age, param: "be:testabzug.alter" } } } }
                    - or:
                        - { equals: { field: household.marital_status, value: married } }
                        - { in: { field: household.marital_status, values: [single] } }
              - id: unterstuetzte
                card: abschluss
                type: list
                text: { de: "Unterstützte Personen?" }
                target: household.supported_persons
                show_if:
                  or:
                    - any: { list: household.persons, where: { in: { field: person.employment, values: [self_employed_main] } } }
                    - count: { list: household.children, at_least: 2 }
                    - count: { list: household.children, where: { exists: { field: child.birth_year } }, at_least: "be:testabzug.anzahl" }
                    - { equals: { field: household.withholding_tax, value: true } }
            exits:
              - id: test-ende
                card: abschluss
                condition:
                  and:
                    - equals: { field: household.withholding_tax, value: true }
                    - exists: { field: household.supported_persons }
                text: { de: "Erfundener Hinweis." }
                source: { source: be-test-merkblatt, locator: "Ziffer 1" }
            """,
    };

    private CatalogFixture(string directory)
    {
        Directory = directory;
    }

    /// <summary>Katalogordner mit dem Unterordner 2099.</summary>
    public string Directory { get; }

    public string YearDirectory => Path.Combine(Directory, Year.ToString(CultureInfo.InvariantCulture));

    public static CatalogFixture Create()
    {
        var directory = Path.Combine(Path.GetTempPath(), "taxbear-catalog-" + Guid.NewGuid().ToString("N"));
        var fixture = new CatalogFixture(directory);
        System.IO.Directory.CreateDirectory(fixture.YearDirectory);
        foreach (var (name, content) in Files)
        {
            fixture.Write(name, content);
        }

        return fixture;
    }

    public string Read(string file) => File.ReadAllText(Path.Combine(YearDirectory, file));

    public void Write(string file, string content) =>
        File.WriteAllText(Path.Combine(YearDirectory, file), content.ReplaceLineEndings("\n") + "\n");

    /// <summary>Ersetzt genau eine Stelle in einer Datei des Steuerjahrs.</summary>
    public void Replace(string file, string old, string replacement)
    {
        var content = Read(file);
        var index = content.IndexOf(old, StringComparison.Ordinal);
        if (index < 0 || content.IndexOf(old, index + old.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidOperationException($"«{old}» kommt in {file} nicht genau einmal vor.");
        }

        File.WriteAllText(Path.Combine(YearDirectory, file), content.Replace(old, replacement, StringComparison.Ordinal));
    }

    /// <summary>Hängt Zeilen an eine Datei an, z. B. einen weiteren Eintrag am Ende einer Liste.</summary>
    public void Append(string file, string text) =>
        File.AppendAllText(Path.Combine(YearDirectory, file), text.ReplaceLineEndings("\n") + "\n");

    public void Delete(string file) => File.Delete(Path.Combine(YearDirectory, file));

    public void Dispose()
    {
        if (System.IO.Directory.Exists(Directory))
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
    }
}
