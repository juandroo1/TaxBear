# Plan 001 – TaxBear: Natürliche Personen Kanton Bern

Bezieht sich auf: `spec.md` Version 0.3

## 1. Architektur

```
Browser
 └─ Blazor WebAssembly (TaxBear.Web.Client)
      ├─ Fragebogen (Fragen aus dem Katalog, Bedingungen auswerten)
      ├─ Regel-Engine (TaxBear.Domain, läuft im Browser)
      ├─ Auswertung, Checkliste, Druckansicht
      └─ Antworten im Arbeitsspeicher und im sessionStorage des Tabs;
         localStorage nur nach Zustimmung
        │  GET /api/catalog/{jahr} (für jedes angebotene Steuerjahr, unabhängig von der
        │                           Jahreswahl; immer der ganze Katalog: Fragen,
        │                           Abzugsangaben, verifizierte Parameter)
        │  POST /api/feedback      (nur Text, Art, Regel-ID, Steuerjahr)
        │  POST /api/stats/event   (nur «gestartet» / «abgeschlossen»)
        ▼
ASP.NET Core (TaxBear.Web)
 ├─ statische Seiten (Start, Methodik, Impressum, Datenschutz) per Static SSR
 ├─ Katalog-API: liest catalog/<jahr>/*.yaml aus dem Image, validiert beim Start,
 │  filtert Unverifiziertes, liefert gecachtes JSON
 ├─ Feedback- und Statistik-API mit Rate-Limiting
 ├─ Security-Header (u. a. Content-Security-Policy) als Middleware
 ├─ /health
 └─ CLI-Befehle: catalog validate | catalog fingerprint | feedback list | feedback done
        │
        ▼
PostgreSQL (Feedback, Tageszähler; später Konten für Spec 002)

catalog/<jahr>/*.yaml (im Git, Quelle der Wahrheit) ──Docker-Build──► Image ──► Katalog-API
```

Begründung: Die Antworten bleiben im Browser, weil Fragebogen und Regeln als WebAssembly laufen. Der Server liefert nur den öffentlichen Katalog. Die Regeln sind trotzdem normaler, testbarer C#-Code. Der Katalog wird nicht in die Datenbank kopiert: Jede Änderung läuft über einen Pull Request und ein neues Image. Eine Kopie brächte nur Import-Logik und das Risiko, dass Datenbank und Git auseinanderlaufen.

### Render-Modi, Zustand und Requests

- Inhaltsseiten (Start, Methodik, Impressum, Datenschutz) laufen als Static SSR.
- Fragebogen, Auswertung und Checkliste bilden eine einzige interaktive Seite (Interactive WebAssembly). Die Schritte wechseln innerhalb der Seite, nicht über eigene Routen. Grund: Bei Interaktivität pro Seite ist der Router statisch, und jeder Seitenwechsel baut die interaktive Komponente neu auf.
- Das Prerendering zeigt nur einen Ladezustand (`RendererInfo.IsInteractive`) und lädt keine Daten. So läuft die Initialisierung nicht doppelt, und kein Code braucht im Prerendering den Browser-Speicher.
- Der Zustand liegt in einem Service im WASM-Client und wird im `sessionStorage` des Tabs gespiegelt. Er übersteht Seitenwechsel (z. B. zum Impressum) und Reloads und verschwindet, wenn der Tab geschlossen wird. Mit Zustimmung liegt er zusätzlich im `localStorage`. «Daten löschen» leert beide Speicher.
- Keine Antworten in URLs. Keine Requests, die von Antworten abhängen: Die Kataloge aller angebotenen Steuerjahre werden immer vollständig geladen, auch das nicht gewählte Jahr; kein Lazy Loading abhängig von Antworten.
- Keine Interactive-Server-Komponenten, also keine SignalR-Verbindung.
- Geprüft in Task 0.2 mit E2E-Tests gegen den Docker-Stack: Beim Wechsel auf eine statische Seite und zurück bleibt das Dokument erhalten (Enhanced Navigation), die WebAssembly-Laufzeit läuft weiter und der Zustand kommt aus dem Arbeitsspeicher. Nach einem Reload kommt er aus dem `sessionStorage`, ein neuer Tab beginnt leer. Der Browser öffnet keine WebSocket-Verbindung und kontaktiert nur den eigenen Origin.

### Domain im Client

- `TaxBear.Domain` enthält Antwortmodell, Bedingungslogik, Katalog-Verträge (DTOs) und Regeln. Das Projekt bleibt trimming-sicher: keine Reflection, JSON nur über System.Text.Json mit Source-Generator. Die Zuordnung «Frage → Feld im Profil» läuft über eine explizite Registry, nicht über Reflection.
- `TaxBear.Catalog` läuft nur auf dem Server und in der CLI. Es liest die YAML-Dateien (YamlDotNet), prüft sie gegen JSON-Schemas und semantisch und erzeugt das JSON für die API.
- `TaxBear.Web.Client` referenziert nur `TaxBear.Domain`. Ein Architekturtest prüft das.
- Fehler durch Trimming zeigen sich nur im Release-Build. Deshalb laufen die E2E-Tests gegen den Docker-Stack, und Trim-Warnungen gelten wie alle Warnungen als Fehler.
- CHF-Beträge werden in einer festen eigenen Schreibweise ausgegeben (z. B. «1'234.50»), unabhängig von der Kultur in Browser, Server und Container.

### Ladezeit

- Massnahmen: Trimming (Standard), komprimierte und versionierte Assets über `MapStaticAssets`, kein AOT, Preloading der WASM-Dateien gemäss aktueller .NET-10-Doku. `InvariantGlobalization` im Client geprüft und verworfen (Entscheidungsprotokoll).
- Ziele aus spec.md, Abschnitt 6: Startseite mit Largest Contentful Paint unter 2 s, Fragebogen bei leerem Cache in unter 5 s bedienbar.
- Baseline aus Task 0.2 (Docker-Stack lokal, Chromium headless, 10 Mbit/s, 100 ms Latenz, CPU vierfach verlangsamt, leerer Cache, je 5 Durchläufe): Fragebogen direkt aufgerufen im Median rund 4.1 s bis bedienbar, 2.3 MB übertragen; Largest Contentful Paint der Startseite 0.3 s (gleiche Drosselung, nicht Lighthouse). Ohne CPU-Drosselung ist der Fragebogen nach 2.7 s bedienbar; die Drosselung greift also. Über die Startseite ist der Fragebogen nach dem Klick nicht schneller bedienbar, weil die Startseite nichts für WebAssembly vorlädt (`ResourcePreloader` gibt dort keine Preload-Links aus). Die Messung läuft mit `dotnet test tests/TaxBear.E2E` und schreibt `TestResults/e2e/ladezeit.md`.

## 2. Tech-Stack

| Bereich | Wahl | Begründung |
|---|---|---|
| Plattform | .NET 10 (LTS), SDK über `global.json` fixiert | Kernkompetenz; dieselbe SDK-Linie lokal, in CI und in Docker |
| UI | Blazor Web App: Static SSR für Inhaltsseiten, Interactive WebAssembly für Fragebogen und Auswertung | Datenschutz (Antworten bleiben im Browser), gute SEO für Inhaltsseiten |
| Styling | Eigenes CSS mit Design-Tokens, keine externen Fonts oder CDNs | Keine Drittanbieter, volle Kontrolle |
| Datenbank | PostgreSQL 19 mit EF Core (Npgsql) für Feedback und Tageszähler | Wie vorgegeben (Version siehe Entscheidungsprotokoll); bereit für Konten in Spec 002 |
| Katalogdateien | YAML (YamlDotNet, nur Server) mit JSON-Schema-Validierung und semantischer Prüfung in C# | Lesbar und reviewbar im Pull Request; die Schemas helfen auch beim Bearbeiten im Editor |
| Tests | xUnit v3 auf der Microsoft Testing Platform, bUnit (Komponenten), Playwright für .NET (E2E), Deque axe über Playwright (Barrierefreiheit) | Siehe Entscheidungsprotokoll |
| Betrieb | Docker Compose; Caddy als Reverse Proxy mit TLS (Produktion); Security-Header und Rate-Limiting in der App | Einfach, ein Server reicht für die Demo; Header und Limits sind lokal testbar |

MAUI ist nicht vorgesehen: Eine App-Store-Version bringt für die Demo keinen Mehrwert. Ob die Web-App als PWA installierbar wird, ist eine offene Frage (spec.md, Abschnitt 8).

## 3. Regelmodell

### Antworten

`TaxpayerProfile` ist ein typisiertes Modell der Antworten:

- **Haushalt:** Steuerpflicht (Wohnsitz im Kanton Bern, ganzjährige Steuerpflicht, Quellensteuer mit ordentlicher Steuererklärung), Zivilstand (ledig, verheiratet bzw. eingetragene Partnerschaft, getrennt, geschieden, verwitwet), Wohnsituation (z. B. allein, mit Kindern, im Konkubinat), eine oder zwei steuerpflichtige Personen, Kinder, unterstützte Personen.
- **Person:** Erwerbssituation als Mehrfachauswahl (unselbständig im Haupt- oder Nebenerwerb, selbständig im Haupt- oder Nebenerwerb, nicht erwerbstätig, im Ruhestand), Anschluss an eine Pensionskasse, Einkommenszahlen (Nettolohn je Arbeitgeber, Einkommen aus selbständiger Erwerbstätigkeit), Arbeitsweg (Etappen mit Verkehrsmittel und Distanz, Arbeitstage, Homeoffice-Tage, Grund fürs Auto, Geschäftsfahrzeug oder vom Arbeitgeber bezahlte Fahrten), Verpflegung (Verbilligung durch den Arbeitgeber, Heimkehr über Mittag möglich, Schicht- und Nachtarbeit), Wochenaufenthalt, Weiterbildung (Kosten, Beitrag des Arbeitgebers), Säule 3a (Einzahlung, Nachzahlung), Pensionskasse (Einkauf, freiwillige Vorsorge Selbständiger), Sozialversicherungsbeiträge (Selbständige, Nichterwerbstätige), Posten des Geschäftsaufwands (Selbständige).
- **Kind:** Jahrgang, Wohnort (im eigenen Haushalt, beim anderen Elternteil, alternierend), elterliche Sorge (gemeinsam oder allein), Obhut, Ausbildung und auswärtige Ausbildung, Drittbetreuung (Art, Kosten, Subventionen wie Betreuungsgutscheine), Unterhaltsbeiträge (bezahlt oder erhalten). Welche weiteren Merkmale die Zuordnung bei getrennt veranlagten Eltern und der Unterstützungsabzug brauchen, steht in `abzuege.md`, Abschnitt I («Hinweise für das Antwortmodell»).
- **Haushaltsweite Themen:** Versicherungsprämien, Prämienverbilligung, Sparzinsen, Krankheits- und Unfallkosten mit Rückerstattungen, behinderungsbedingte Kosten, Vergabungen, Parteibeiträge, private Schuldzinsen, Unterhaltsbeiträge an den früheren Ehegatten, Reineinkommen und weitere Bemessungsgrössen, wie die Quellen sie definieren (alle optional).

Antworten haben drei Zustände: «nicht gefragt», «weiss nicht» und ein Wert (`Answer<T>`). «Weiss nicht» führt zu «Bitte prüfen». Alle Beträge sind optional (`decimal?`). Abgeleitete Grössen (z. B. «beide erwerbstätig», Alter am Stichtag) berechnet die Domain in C#. Bedingungen dürfen sie verwenden.

### Regeln

```csharp
public interface IDeductionRule
{
    string Id { get; }                                  // z. B. "fahrkosten"
    IReadOnlyCollection<string> InputFields { get; }    // für die Prüfung «jede Regel bekommt ihre Fragen»
    IReadOnlyCollection<ParameterRef> Parameters { get; }
    RuleEvaluation Evaluate(TaxpayerProfile profile, TaxYearParameters p);
}

public sealed record RuleEvaluation(
    string RuleId,
    IReadOnlyList<ResultLine> Lines,                    // je Steuerhoheit, Steuerart und Bezug eine Zeile
    IReadOnlyList<Tip> Tips);                           // «Tipp fürs nächste Jahr», unabhängig vom Status

public sealed record ResultLine(
    JurisdictionId Jurisdiction,                        // aus dem Katalog: BE, CH
    TaxKind TaxKind,                                    // Income | Wealth (Vermögen nur Kanton)
    Scope Scope,                                        // Household | Person(i) | Child(j) | SupportedPerson(k)
    Applicability Status,                               // Likely | NeedsCheck | Automatic | NotApplicable | NotOffered
    decimal? Limit,                                     // Höchstbetrag oder Pauschale, falls bestimmbar
    decimal? Deductible,                                // abziehbarer Betrag, falls die Eingaben reichen
    Calculation Calculation,                            // Berechnungsweg als Textschlüssel und Werte
    IReadOnlyList<MessageRef> OpenQuestions,            // Textschlüssel aus dem Katalog, für «Bitte prüfen»
    IReadOnlyList<ParameterRef> UsedParameters);        // für Quellenangaben
```

- Eine Regel pro Abzug, rein funktional, ohne Zugriff auf Infrastruktur. Die Logik darf je Steuerhoheit verschieden sein (z. B. Zweiverdienerabzug: andere Berechnung beim Kanton als beim Bund).
- Beträge, Sätze, Grenzen und Altersgrenzen kommen ausschliesslich aus `TaxYearParameters`. Das gilt auch für Fragebedingungen: Sie referenzieren Parameter statt Zahlen.
- `NotOffered` heisst: Diesen Abzug gibt es bei dieser Steuerhoheit nicht (z. B. auswärtige Ausbildung beim Bund). Die Auswertung zeigt das als «nur Kanton» bzw. «nur Bund».
- Steuerhoheiten kommen aus dem Katalog: `BE` (Kantons- und Gemeindesteuern) und `CH` (direkte Bundessteuer). Kirchensteuer und Gemeinde spielen für die Abzüge keine Rolle. Beim Kanton gibt es Abzüge auf dem Einkommen und auf dem Vermögen.
- Bezug: Gilt ein Abzug pro Person, pro Kind oder pro unterstützte Person, liefert die Regel je eine Zeile. Ob ein Höchstbetrag pro Person, pro Ehepaar, pro Kind oder pro unterstützte Person gilt, ist eine Eigenschaft des Parameters und kommt aus der Quelle.
- Familien: Die Zuordnung bei getrennten, geschiedenen und unverheirateten Eltern richtet sich nach den Quellen zur Familienbesteuerung (Task 1.3; `abzuege.md`, Abschnitt I). Das betrifft Kinderabzug, Drittbetreuung, Versicherungsabzug je Kind, Alleinstehendenabzug je Kind und Unterhaltsbeiträge. TaxBear wertet immer die Steuererklärung einer steuerpflichtigen Person bzw. eines Ehepaars aus; der andere Elternteil füllt TaxBear separat aus.
- Selbständige: Private Abzüge wie bei Angestellten. Vorsorge (Säule 3a ohne Pensionskasse, freiwillige berufliche Vorsorge, Einkauf); berechnet wird der Höchstbetrag der Säule 3a nach dem Erwerbseinkommen. Sozialversicherungsbeiträge berechnet TaxBear nicht; es zeigt sie als Geschäftsaufwand mit einem Hinweis (Entscheidungsprotokoll, 2026-12-11; Wortlaut des Hinweises: `abzuege.md`, Frage 19). Den Geschäftsaufwand zeigt TaxBear als Checkliste typischer Posten mit Bedingungen, Belegen und Quellen, aber ohne Beträge, weil diese aus der Buchhaltung kommen (`abzuege.md`, Abschnitt L). Land- und Forstwirtschaft gehört nicht zu Version 1.
- Rentner und Nichterwerbstätige: Es gelten die Regeln ohne Bezug zur Erwerbstätigkeit. Als eigenen Abzug sehen die Quellen nur die AHV/IV/EO-Beiträge Nichterwerbstätiger vor (Task 1.2; `abzuege.md`, Abschnitt H).
- Steuerjahre: Die Regeln rechnen mit den Parametern des gewählten Steuerjahrs (spec.md, AK-2.8). Wie eine Regel Unterschiede zwischen den Jahren abbildet, die mehr als Beträge betreffen (z. B. einen neuen Abzug), legt Task 2.12 fest; Grundlage ist Abschnitt 4b.
- Steuerpflicht: Der Fragebogen klärt zu Beginn Wohnsitz und ganzjährige Steuerpflicht. Quellenbesteuerte mit ordentlicher Steuererklärung durchlaufen den normalen Ablauf. Bei Wohnsitz ausserhalb des Kantons, unterjähriger Steuerpflicht oder Quellensteuer ohne ordentliche Steuererklärung zeigt TaxBear einen Hinweis und endet.

### Fragen

- `questions.yaml`: ID, Typ (ja/nein, Auswahl, Mehrfachauswahl, Zahl, Betrag, Jahr, Liste), Texte (de; fr vorbereitet), Hilfetext («Warum fragen wir das?»), Zielfeld im `TaxpayerProfile`, Bedingung für die Anzeige, Fragekarte (Gruppierung), Wiederholung (pro Person, pro Kind, pro unterstützte Person), Grenzen für Eingaben, ob «Weiss nicht» möglich ist.
- Ablauf: Zuerst der Einstieg (Steuerjahr, falls mehrere angeboten werden; Steuerpflicht, Zivilstand, Personen, Erwerbssituation je Person), dann eine Themenwahl als Mehrfachauswahl («Was trifft auf dich bzw. euch zu?»), dann nur die Fragen zu den zutreffenden Situationen und Themen. Folgefragen für Selbständige, Nichterwerbstätige und Rentner erscheinen nur in diesen Fällen.
- Bedingungen sind strukturiert (`equals`, `in`, `greater_than`, `less_than`, `exists`, `any`, `count`, `and`, `or`, `not`; je Bedingung genau ein Operator) auf Profilfelder und abgeleitete Grössen, mit Bezug auf das aktuelle Listenelement. Vergleichswerte aus dem Steuerrecht stehen nur als Parameterreferenz darin (`param: "be:schluessel"`); `equals` vergleicht nur Text oder Ja/Nein, `count` nennt die Mindestanzahl als Parameterreferenz oder als Zahl 2 («mehr als eins»). Keine frei auswertbaren Ausdrücke.
- `catalog validate` prüft seit Task 1.5 eindeutige IDs, die Fragekarten, Antwortmöglichkeiten und Eingabegrenzen, die Parameterreferenzen und dass die Anzeigebedingungen keinen Zyklus bilden. Ab Task 2.1 kommt dazu, dass jede Frage auf ein existierendes Feld zielt und jede Bedingung gültige Felder referenziert, ab Task 3.1, dass jede Regel die Fragen zu ihren `InputFields` bekommt (Entscheidungsprotokoll, 2026-12-11). Dass `InputFields` vollständig ist, sichern die Fallbeispiele und ein Test aus Task 2.1.

### Parameter

```yaml
# catalog/2026/parameters.be.yaml – die Steuerhoheit ergibt sich aus der Datei, das Jahr aus dem Ordner
parameters:
  - key: fahrkosten.max
    kind: cap          # cap | flat | min | rate | percent | age_limit | threshold | step | duration | count | date
    unit: CHF          # CHF | CHF_per_km | CHF_per_day | CHF_per_week | percent | years | count | hours | days
                       # | minutes_per_day | decibel | level | calendar_year | month_day
    scope: person      # person | household | child | supported_person
    value: null        # bis zur Erfassung null, nie 0 als Platzhalter; Prozent als Zahl in Prozent (3 = 3 %);
                       # Tag und Monat (month_day) als "--MM-TT" in Anführungszeichen
    source: be-abzuege-2026                           # ID im Register des Steuerjahrs (sources.yaml)
    locator: "Abzüge 2026 auf einen Blick, Ziffer 6.1" # Fundstelle in der Quelle
    note: null         # optional
    verified: null     # setzt nur Sandro: { by: sandro, at: 2026-12-12, fingerprint: "…" }
```

- Schlüssel enthalten weder Jahr noch Steuerhoheit. Ein neues Steuerjahr ist eine Kopie des Ordners mit neuen Werten (AK-6.3).
- Ein Katalog verweist nur auf Quellen aus dem Register seines Steuerjahrs (AK-6.5). Abrufdatum, Prüfsumme und Web-Archiv-Link stehen nur dort; der Lader löst die ID auf. Werte des Vorjahrs sind nie Platzhalter; bis zur Erfassung bleibt `value` leer.
- Der `fingerprint` ist SHA-256 über eine feste JSON-Form aus Art des Eintrags, Steuerjahr, Steuerhoheit (bei Parametern), dem ganzen Eintrag ohne `verified` und ID, URL und SHA-256 jeder Quelle, auf die der Eintrag verweist (Entscheidungsprotokoll, 2026-12-11). Ändert sich davon etwas, ist die Verifizierung ungültig, und `catalog validate` meldet einen Fehler (AK-6.4). Kommentare, Reihenfolge der Felder und Schreibweise (z. B. `0.70` statt `0.7`) zählen nicht. `catalog fingerprint <jahr> <be|ch|deduction> <id>` zeigt Sandro die geprüften Angaben, die Quellen und den Fingerprint; eintragen tut ihn nur Sandro (README, «Katalog»).
- `deductions.yaml` enthält je Abzug: ID, Art (`deduction`, `hint` oder `checklist`), Titel, Kurzerklärung, Bezug, je Steuerhoheit die Steuerarten, ob die Quelle den Abzug als automatisch ausweist, die verwendeten Parameter und die Quellen; Ort in der Steuererklärung (Abschnitt, Ziffer im Formular oder beides, mit dem Jahr der Wegleitung, aus der er stammt, für den Vermerk «gemäss Wegleitung <Vorjahr>» nach AK-3.2), Ziffer der Veranlagungsverfügung, Bedingungen und Belege (auf Wunsch nur für einzelne Steuerhoheiten), bei Checklisten die Posten mit Einzelangaben und Belegen (ebenso auf Wunsch nur für einzelne Steuerhoheiten), Texte für «Bitte prüfen» und einen Verifizierungsvermerk wie bei den Parametern (AK-6.2). Jede Angabe nennt ihre Quelle als ID mit Fundstelle, für jede Steuerhoheit, für die sie gilt, mindestens eine Quelle, die das Register für diese Steuerhoheit führt; `catalog validate` prüft das (Entscheidungsprotokoll, 2026-12-11).
- Texte der Abzüge nennen Beträge, Prozentsätze, Grenzen und Fristen nur als Platzhalter `{be:schluessel}` bzw. `{ch:schluessel}`; der Parameter steht beim Abzug für diese Steuerhoheit unter `parameters`, und `catalog validate` prüft das (Entscheidungsprotokoll, 2026-12-11). Nennt eine Angabe für Kanton und Bund je einen Wert, steht sie je Steuerhoheit einmal mit dem eigenen Platzhalter. Die Anzeige (Phase 4) setzt den Wert mit seiner Einheit ein, z. B. «CHF 7'000», «3 %», «1 Stunde», «20 Jahre», «60 Minuten pro Tag» oder «41 dB»; bei `count`, `level` und `calendar_year` nur die Zahl. Altersgrenzen (Art `age_limit`) erscheinen nur als Zahl, damit die Texte den Wortlaut der Quelle übernehmen, z. B. «das {…}. Altersjahr noch nicht vollendet» (Entscheidungsprotokoll, 2026-12-11). Die Texte sind so formuliert, dass sie mit diesen Formen grammatisch stimmen, z. B. «die letzten {…} vor dem Einkauf» statt «in den {…} vor dem Einkauf». Hat ein Parameter keinen Wert, bleibt der Abzug ausgeblendet.
- `catalog.yaml` je Jahr: Status (`draft` oder `published`), Veröffentlichungsdatum (nur bei `published`), `taxpayer_kind: natural_person` und die Steuerhoheiten mit ihren Steuerarten.
- Die Schemas in `catalog/schemas/` (JSON Schema, Draft 7) beschreiben alle Dateien; Editoren mit YAML-Unterstützung prüfen damit schon beim Schreiben. Gelesen wird nach YAML 1.2 (Entscheidungsprotokoll, 2026-12-11).

### Quellen archivieren

- Jede verwendete Quelldatei wird beim Abruf mit SHA-256 erfasst. Eine Kopie liegt ausserhalb des öffentlichen Repos, z. B. im Nachbarordner `../TaxBear-quellen/<jahr>/`; Sandro sichert ihn. Dazu kommt ein Web-Archiv-Link, falls es einen gibt.
- Grund: Dateinamen der Steuerverwaltung enthalten teilweise kein Jahr und werden im Folgejahr ersetzt. Ob wir die Dokumente in einem öffentlichen Repo weiterverbreiten dürfen, ist nicht geklärt.
- Register: `catalog/<jahr>/sources.yaml` führt je Quelle Titel, Herausgeber, Steuerhoheiten, Art, Fassung, URL, Abrufdatum, Grösse, SHA-256, Archivdatei, Web-Archiv-Link und Themen. Im Archiv heisst jede Datei wie die ID ihrer Quelle; `SHA256SUMS` erlaubt die Prüfung mit `sha256sum -c`.
- Web-Archiv: nur ein Snapshot des Internet Archive, dessen Originaldaten byte-gleich mit der archivierten Datei sind. Gibt es keinen und lässt sich keiner anlegen, bleibt der Link leer, mit Vermerk.
- Je Steuerjahr gibt es ein eigenes Register und einen eigenen Archivordner. Eine Quelle, die in mehreren Jahren gilt, steht in jedem dieser Register, und ihre Datei liegt in jedem Jahresordner (z. B. die BVV 3 in 2026 und 2027).

## 4. Katalog Steuerjahr 2026

Quellen: Das Register `catalog/2026/sources.yaml` führt alle Quellen mit Fassung, Prüfsumme und Archiv (Task 1.1; Freigabe im Entscheidungsprotokoll vom 2026-12-10). In Klammern die ID im Register:

- Kanton Bern: «Abzüge 2026 auf einen Blick», Seite 2 des Infoblatts «Steuererklärung für unterjährige Steuerpflicht 2026» (`be-abzuege-2026`). Die Spalte «Ziffer» nennt die Ziffern der Veranlagungsverfügung (Fussnote 1). Fussnote 2 markiert die automatisch gewährten Abzüge.
- Kanton Bern: Wegleitung natürliche Personen 2025 (`be-wegleitung-np-2025`), bis die Wegleitung 2026 erscheint. Quelle für den Ort in der Steuererklärung, für Bedingungen und Belege.
- Bund: Rundschreiben der ESTV zur kalten Progression für das Steuerjahr 2026 (`ch-rs-215`) und Wegleitung zu Formular 2a für 2026 (`ch-wegleitung-2a-2026`).
- Berufskosten: Berufskostenverordnung des Kantons (`be-bkv`) und des EFD (`ch-berufskostenverordnung`), dazu TaxInfo zum Geschäftsfahrzeug (`be-taxinfo-geschaeftsfahrzeug`).
- Säule 3a, Nachzahlung (Einkauf) ab 2026: Kreisschreiben Nr. 18a der ESTV (`ch-ks-18a`) und BVV 3 (`ch-bvv3`). Die Tabelle des Kantons erwähnt die Nachzahlung nicht.
- Einkauf in die Pensionskasse: BVG (`ch-bvg`) und TaxInfo «Berufliche Vorsorge» (`be-taxinfo-berufliche-vorsorge`).
- Familienbesteuerung: Merkblätter 12 und 6 des Kantons (`be-mb12-familienbesteuerung`, `be-mb06-trennung-scheidung-konkubinat`), Kreisschreiben Nr. 30 der ESTV (`ch-ks-30`) und TaxInfo zu Unterhalt, Kinderdrittbetreuung, auswärtiger Ausbildung, Alleinstehenden, Konkubinat, Unterstützung und Versicherungsabzug (`be-taxinfo-unterhalt-getrennte-veranlagung`, `be-taxinfo-kinderdrittbetreuung`, `be-taxinfo-auswaertige-ausbildung`, `be-taxinfo-alleinstehende`, `be-taxinfo-konkubinat`, `be-taxinfo-unterstuetzung`, `be-taxinfo-versicherungsabzug`).
- Selbständige: Wegleitung (Formular 9, S. 34–62), Abschreibungsverordnung des Kantons (`be-abv`), Merkblätter N 1/2007 (Kanton und Bund) und A 1995 der ESTV (`ch-mb-n1-2007`, `ch-mb-a-1995-geschaeftsbetriebe`), Kreisschreiben Nr. 18a (`ch-ks-18a`) und TaxInfo zu Säule 3a, 2. Säule bei Selbständigen, Geschäftsfahrzeug, selbständiger Erwerbstätigkeit, Spesen, Abschreibungen, Rückstellungen, Delkredere, Verlustvortrag, Privatanteilen, Leasing, Aufbewahrungspflicht und Bussen (`be-taxinfo-saeule-3a`, `be-taxinfo-bv-selbstaendige`, `be-taxinfo-geschaeftsfahrzeug` und die übrigen Einträge mit dem Thema `selbstaendige` im Register). Ausbildungskosten volljähriger Kinder und Zweitausbildung: TaxInfo (`be-taxinfo-ausbildungskosten-studium`, `be-taxinfo-zweitausbildung`).
- Krankheits-, Unfall- und behinderungsbedingte Kosten: Kreisschreiben Nr. 11 der ESTV (`ch-ks-11`; Nr. 11a gilt erst ab 2027) und TaxInfo zu behinderungsbedingten Kosten, zu Krankheits- und Unfallkosten und zum Aufenthalt im Alters- oder Pflegeheim (`be-taxinfo-behinderungsbedingte-kosten`, `be-taxinfo-krankheits-unfallkosten`, `be-taxinfo-alters-pflegeheim`). Aus- und Weiterbildung: Kreisschreiben Nr. 42 (`ch-ks-42`) und TaxInfo «Berufsorientierte Aus- und Weiterbildung» (`be-taxinfo-weiterbildung`).
- Quellenbesteuerte mit ordentlicher Steuererklärung: Info und Antragsformular zur nachträglichen ordentlichen Veranlagung (`be-info-nov`, `be-formular-nov-ansaessige`) und TaxInfo dazu.
- Nichterwerbstätige und Rentner: Wegleitung, Gesetze, BVV 3, BVG, Kreisschreiben Nr. 18a und TaxInfo «Berufliche Vorsorge»; weitere Quellen braucht es nicht (Task 1.2).
- Rechtsgrundlagen: DBG (`ch-dbg`), StG (`be-stg`), BVV 3 und BVG in der Fassung, die am 1. Januar 2026 in Kraft war.

Die Angaben je Abzug (Ort in der Steuererklärung, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Bezug, Steuerart, Parameter ohne Werte und Änderungen 2027) stehen in `abzuege.md`: Teil Erwerb und Allgemeines aus Task 1.2, Teil Familie aus Task 1.3, Teil Selbständige aus Task 1.4.

Arbeitsliste, Stand «Abzüge 2026 auf einen Blick». VV = Ziffer der Veranlagungsverfügung. «Art» folgt Fussnote 2 der Quelle. Die Spalten Kanton und Bund zeigen, bei welcher Steuerhoheit es den Abzug gibt; bei Zeilen aus der Übersicht, wo sie einen Wert nennt.

| VV | Abzug | Art | Kanton | Bund |
|---|---|---|---|---|
| – | Allgemeiner Abzug | automatisch | ja | – |
| – | Abzug für Verheiratete | automatisch | ja, auch Vermögen | ja |
| 1.1 | Säule 3a mit / ohne Pensionskasse | selbst | ja | ja |
| – | Säule 3a: Nachzahlung ab 2026 (nicht in der Übersicht) | selbst | ja | ja |
| – | Einkäufe in die Pensionskasse (nicht in der Übersicht) | selbst | ja | ja |
| 1.2 | Abzug für Alleinstehende mit eigenem Haushalt (+ je Kind) | selbst | ja | – |
| 2.1 | Zweiverdienerabzug | automatisch | ja | ja |
| 2.1 | Kinderabzug | selbst (Kinder angeben) | ja, auch Vermögen | ja |
| 2.1 | Kinderdrittbetreuungskosten | selbst | ja | ja |
| 2.1 | Auswärtige Ausbildung je Kind | selbst | ja | – |
| 4.2 | Versicherungsabzug (Zuschlag je unterstützte Person nur Bund) | selbst | ja | ja |
| 4.4 | Mitgliederbeiträge und Zuwendungen an politische Parteien | selbst | ja | ja |
| 5.2 | Unterstützungsabzug | selbst | ja | ja |
| 5.3 | Vergabungen | selbst | ja | ja |
| 5.4 | Selbst getragene Krankheits- und Unfallkosten | selbst | ja | ja |
| – | Behinderungsbedingte Kosten (nicht in der Übersicht) | selbst | ja | ja |
| 6.1 | Fahrkosten | selbst | ja | ja |
| 6.2 | Auswärtige Verpflegung, inkl. Schicht- und Nachtarbeit (Schicht nicht in der Übersicht) | selbst | ja | ja |
| 6.3 | Wochenaufenthalt (Ziffer in der Übersicht nur für die Verpflegung) | selbst | ja | ja |
| 6.4 | Übrige Berufskosten | selbst | ja | ja |
| 6.5 | Berufskosten Nebenerwerb | selbst | ja | ja |
| 6.6 | Berufsorientierte Aus- und Weiterbildungskosten | selbst | ja | ja |
| – | Unterhaltsbeiträge an den Ehegatten (nicht in der Übersicht) | selbst | ja | ja |
| – | Kinderalimente (nicht in der Übersicht) | selbst | ja | ja |
| – | Private Schuldzinsen (nicht in der Übersicht) | selbst | ja | ja |
| – | Abzug für kleine bis mittlere Einkommen | automatisch | ja | – |
| – | Nichterwerbstätige: AHV/IV/EO-Beiträge (nicht in der Übersicht) | selbst | ja | ja |
| – | Selbständige: Beiträge an die 2. Säule, die nicht im Lohnausweis stehen (nicht in der Übersicht) | selbst | ja | ja |
| – | Selbständige: Sozialversicherungsbeiträge (Geschäftsaufwand, ohne Berechnung; nicht in der Übersicht) | Hinweis | ja | ja |
| – | Selbständige: Checkliste Geschäftsaufwand, ohne Beträge (nicht in der Übersicht) | Checkliste | ja | ja |

Die Tabelle ist eine Arbeitsliste, keine Quelle. Die Angaben je Abzug stehen in `abzuege.md`. Beträge werden nicht aus dieser Tabelle, sondern direkt aus den Quellen in die Parameterdateien übernommen.

### Fallbeispiele

- `tests/cases/<jahr>/*.yaml`, ein Ordner je Steuerjahr: Profil, erwartete Ergebnisse (Status und Beträge je Regel, Steuerhoheit, Steuerart und Bezug) und Begründung mit Fundstelle. Regeln, die ein Fall nicht aufführt, müssen «nicht anwendbar» ergeben.
- Die Fallbeispiele laufen in `dotnet test` (TaxBear.Domain.Tests), nicht in `catalog validate`.
- Sandro leitet die erwarteten Werte selbst aus den Quellen her. Claude darf Fallbeispiele vorschlagen und Profile erfassen, aber keine erwarteten Werte festlegen.
- Je Steuerjahr mindestens 30 Fälle, darunter die Personas und der Referenzfall aus spec.md sowie:
  - Grenzfälle: Höchstbeträge genau erreicht, Selbstbehalt bei Krankheitskosten knapp über und unter der Grenze
  - Verheiratete mit einem und mit zwei Einkommen, Alleinerziehende
  - unverheiratete Eltern mit gemeinsamer Sorge und alternierender Obhut; Elternteile, die Unterhalt zahlen bzw. erhalten
  - Selbständige im Haupt- und im Nebenerwerb, Rentner, Quellenbesteuerte mit ordentlicher Steuererklärung
  - Nebenerwerb, Wochenaufenthalt, Schichtarbeit, behinderungsbedingte Kosten
- Abdeckung (automatisch geprüft): Jede Regel kommt bei jeder Steuerhoheit, bei der es sie gibt, in mindestens einem Fall mit Status «wahrscheinlich möglich» bzw. «automatisch» und in mindestens einem Fall mit «nicht anwendbar» vor.
- 2027: Claude übernimmt die Profile aus 2026; die erwarteten Werte leitet Sandro mit den Quellen 2027 her (Task 2.13).

## 4b. Katalog Steuerjahr 2027

Quellen: Das Register `catalog/2027/sources.yaml` führt die Quellen, die für 2027 schon vorliegen (Task 1.1b; Freigabe im Entscheidungsprotokoll vom 2026-12-10). In Klammern die ID im Register:

- Kanton Bern: «Abzüge 2027 auf einen Blick» von TaxInfo (`be-taxinfo-ueberblick-abzuege-2027`), aufgebaut wie die Übersicht 2026: Ziffern der Veranlagungsverfügung (Fussnote 1), automatisch gewährte Abzüge (Fussnote 2), Änderungen zum Vorjahr farbig hinterlegt.
- Kanton Bern: StG in der Fassung ab 1. Januar 2027 mit der Steuergesetzrevision 2027 (`be-stg`), dazu die TaxInfo-Seiten «Steuergesetzrevision 2027» (`be-taxinfo-steuergesetzrevision-2027`) und «Ausgleich der kalten Progression» (`be-taxinfo-kalte-progression`).
- Bund: DBG in der Fassung ab 1. Januar 2027 (`ch-dbg`), Rundschreiben 220 der ESTV zur kalten Progression für 2027 (`ch-rs-220`) und Kreisschreiben Nr. 11a (`ch-ks-11a`), das ab 2027 Nr. 11 ersetzt.
- Säule 3a: BVV 3 in den beiden Fassungen, die 2027 gelten (`ch-bvv3` bis 31. Mai, `ch-bvv3-2027-06` ab 1. Juni), und «Beträge gültig ab dem 1. Januar 2027» des BSV (`ch-bsv-betraege-2027`).

Noch nicht vorhanden:

- Wegleitung 2027 des Kantons: Sie erscheint erst nach dem Steuerjahr. Bis dahin stammt der Ort in der Steuererklärung aus der Wegleitung 2026, sobald diese erschienen ist, mit dem Vermerk «gemäss Wegleitung 2026» (AK-3.2; Task 1.10). Den Abgleich mit der Wegleitung 2027 macht Task 7.5.
- Quellen ohne Jahr aus dem Register 2026 (Kreisschreiben, Merkblätter, TaxInfo-Seiten, Unterlagen zur nachträglichen ordentlichen Veranlagung): Task 1.10 prüft, ob sie 2027 noch gelten, und übernimmt sie.
- Weitere Unterlagen für 2027, z. B. die Wegleitung zu Formular 2a der ESTV: Task 1.10, sobald sie erscheinen.

### Änderungen gegenüber 2026

Ergebnis des Vergleichs in Task 1.1b (2026-12-10): DBG, StG und BVV 3 in den Fassungen 2026 und 2027 (Fussnoten zum Inkrafttreten, Änderungstabelle des StG, Textvergleich) sowie «Abzüge 2026 auf einen Blick» mit «Abzüge 2027 auf einen Blick». Die Tabelle nennt keine Beträge; die Werte 2027 übernimmt Task 1.11 direkt aus den Quellen 2027.

| Thema | Steuerhoheit | Änderung 2027 | Fundstelle 2027 | Folge für TaxBear |
|---|---|---|---|---|
| Säule 3a mit und ohne Pensionskasse | Kanton und Bund | Beträge | `ch-bsv-betraege-2027`, Abschnitt «Gebundene Selbstvorsorge der Säule 3a»; Übersicht 2027 | Parameter 2027 |
| Kinderdrittbetreuungskosten | Bund | Betrag (kalte Progression) | `ch-dbg` Art. 33 Abs. 3; `ch-rs-220` | Parameter 2027 |
| Berufsorientierte Aus- und Weiterbildungskosten | Bund | Betrag (kalte Progression) | `ch-dbg` Art. 33 Abs. 1 Bst. j; `ch-rs-220` | Parameter 2027 |
| Berufsorientierte Aus- und Weiterbildungskosten | Kanton | Keine: Art. T8-1 Abs. 1 Bst. e StG gleicht den Betrag beim ersten Ausgleich der kalten Progression ab 2027 an den Bund an; per 2027 gibt es laut TaxInfo keinen Ausgleich, und die Übersicht 2027 zeigt keine Änderung | `be-stg` Art. T8-1; `be-taxinfo-kalte-progression`, Abschnitt 1 | in Task 1.11 bestätigen |
| Abzug für kleine bis mittlere Einkommen (TaxInfo: «bescheidene Einkommen») | Kanton | Beträge (Steuergesetzrevision 2027) | `be-stg` Art. 40 Abs. 6 und 7 | Parameter 2027 |
| Abzug vom Vermögen für Alleinstehende | Kanton | Neu, automatisch gewährt | `be-stg` Art. 64 Abs. 1 Bst. c; Übersicht 2027, Zeile «Allgemeiner Abzug (Alleinstehende)», Spalte Vermögen | gehört zum allgemeinen Abzug (spec.md, Abschnitt 5); Regel in Task 2.12 |
| Krankheits- und Unfallkosten | Bund | Kreisschreiben Nr. 11a ersetzt Nr. 11 und ist neu gefasst: weitere nicht abziehbare Kosten (im Spital eingesparte Lebenshaltung, Komfort), Bedingungen für Heilbehandlungen, Alternativmedizin und Fortpflanzungshilfen, «besondere Ernährungskosten» statt Diäten mit neuer Pauschale je erkrankte Person, die beim Selbstbehalt zählt | `ch-ks-11a` Ziffern 3, 5, 6 und 7 | Bedingungen und Parameter 2027 nach `abzuege.md`, Abschnitt D; ob der Kanton folgt, klärt Task 1.10 (TaxInfo verweist ab 2027 auf Nr. 11a) |
| Behinderungsbedingte Kosten | Bund | Kreisschreiben Nr. 11a: Pflegeaufwand «mehr als» statt «mindestens» eine Anzahl Minuten, Kriterien für Hör- und Sehbehinderung, Haushaltshilfe unter den Assistenzkosten, Kinderbetreuung nur über dem Abzug für Kinderdrittbetreuung, Arbeitsweg über dem Fahrkostenabzug, Assistenzhunde; Pauschalen nach Ziffer 4.4 nur noch bei Hilflosenentschädigung (neue Beträge), neue Pauschalen für Dolmetscherdienste und Transporte ohne Hilflosenentschädigung | `ch-ks-11a` Ziffern 4, 5 und 7 | Bedingungen und Parameter 2027 nach `abzuege.md`, Abschnitt D; ob der Kanton folgt, klärt Task 1.10 |
| Berufskosten | Kanton und Bund | Keine bekannt: keine künftige Fassung der BKV und keine Fassung 2027 der Berufskostenverordnung des EFD (Stand 2026-12-10) | `be-bkv`, `ch-berufskostenverordnung` (Register 2026) | in Task 1.10 erneut prüfen |
| Einkauf in die Pensionskasse | Kanton und Bund | Keine: BVG Art. 79b gleich in den Fassungen ab 1. Januar 2025 und ab 1. Januar 2027; die Fassung 2027 ändert nur Grenzbeträge | BVG, Fassung ab 1. Januar 2027 (Task 1.10) | Fassung 2027 ins Register 2027 (Task 1.10) |
| Selbständige: Geschäftsaufwand und berufliche Vorsorge | Kanton und Bund | Keine: StG Art. 21 und 32 bis 35, DBG Art. 18, 27 bis 29 und 31 sowie BVG Art. 4, 44 und 66 gleich in den Fassungen 2026 und 2027; keine künftige Fassung der Abschreibungsverordnung des Kantons auf BELEX (Stand 2026-12-11) | `be-stg`, `ch-dbg`; BVG und AbV (Task 1.10) | AbV und TaxInfo-Seiten in Task 1.10 erneut prüfen |
| Ausgleich der kalten Progression | Kanton | Zuständig ist neu der Regierungsrat; per 2027 kein Ausgleich | `be-stg` Art. 3 und 3a; `be-taxinfo-kalte-progression`, Abschnitt 1 | keine Anpassung wegen Teuerung beim Kanton |
| Säule 3a: Begünstigte | Kanton und Bund | Neue Regeln zu den Begünstigten ab 1. Juni 2027 | `ch-bvv3-2027-06` Art. 2 | kein Einfluss auf den Abzug: Art. 7 und 7a unverändert |
| Abzug geleisteter Leibrenten | Kanton | Abziehbar ist neu der Ertragsanteil | `be-stg` Art. 38 Abs. 1 Bst. b und Art. 27 | nicht im Umfang von Version 1 |
| Tarife | Kanton und Bund | Einkommenssteuertarif des Kantons, anwendbar erst ab 2028; Tarife des Bundes (kalte Progression) | `be-stg` Art. 42 und Art. T8-2; `ch-dbg` Art. 36 | keine Steuerberechnung (spec.md, Abschnitt 7) |
| Telearbeit, Quellensteuer, Bescheinigungen | Kanton und Bund | Neue Regeln und Verfahren | `be-stg` Art. 6, 116, 168, 172 und 215; `ch-dbg` Art. 104a | nicht im Umfang |
| Übrige Änderungen | Kanton und Bund | Freigrenze der Vermögenssteuer, juristische Personen, Grundstückgewinne, Bezug, Aufwandbesteuerung, Geldspielgewinne | `be-stg` Art. 2b, 2c, 65, 83, 94a, 97, 100, 102, 106, 143, 164, 176a, 186, 238 und 243; `ch-dbg` Art. 14, 24 und 33 Abs. 4 | nicht im Umfang |

- Für die übrigen Abzüge aus spec.md, Abschnitt 5, zeigen weder die Gesetzestexte noch die beiden Übersichten eine Änderung. Massgebend für den Katalog 2027 sind trotzdem die Quellen 2027 (AK-6.5).
- Für den Teil Erwerb und Allgemeines hat Task 1.2 die Verordnungen und Kreisschreiben verglichen (Zeilen Berufskosten, Einkauf in die Pensionskasse, Krankheits- und Unfallkosten und behinderungsbedingte Kosten; die Kreisschreiben Nr. 11 und 11a Wort für Wort). Nicht verglichen sind Angaben, die nur in Wegleitungen, Merkblättern oder auf TaxInfo-Seiten stehen; das folgt mit Task 1.10 und den Tasks 1.3 und 1.4.
- Eigenmietwert und private Schuldzinsen: In DBG und StG ändern die Fassungen 2027 nichts (spec.md, Abschnitt 8).
- Für den Teil Selbständige hat Task 1.4 die Artikel zur selbständigen Erwerbstätigkeit in StG, DBG und BVG verglichen (Zeile Selbständige). Merkblätter, Kreisschreiben und TaxInfo-Seiten ohne Jahr prüft Task 1.10.

## 5. Datenmodell (PostgreSQL)

```
feedback     (id uuid pk, created_at, year, rule_id null, kind: wrong|missing|other,
              message text, status: new|done)
daily_stats  (day date, year, started int, completed int, pk(day, year))
data_protection_keys (id, friendly_name, xml)   Schlüssel von ASP.NET Core Data Protection
```

- `kind` und `status` liegen als kleingeschriebener Text mit Check-Constraint in der DB, die Zähler haben einen Check-Constraint `>= 0`. Die IDs von `feedback` erzeugt EF als UUIDv7.
- Die Migrationen liegen in `TaxBear.Data`. `web` führt sie beim Start aus, bevor der Server Anfragen annimmt.

- Der Katalog liegt nicht in der Datenbank (Abschnitt 1). Status und `taxpayer_kind` stehen in `catalog/<jahr>/catalog.yaml`.
- Die Katalog-API liefert nur Abzüge, deren Angaben und Parameter alle verifiziert sind (AK-6.2). Mit `TAXBEAR_SHOW_UNVERIFIED=true` (nur lokal) liefert sie alles; Unverifiziertes ist deutlich markiert.
- Feedback: Freitext begrenzt (1'000 Zeichen), kein Speichern von IP-Adresse oder User-Agent. Das Formular bittet, keine persönlichen Angaben einzutragen.

## 6. Datenschutz und Sicherheit

- Antworten werden nur im WebAssembly-Client verarbeitet: im Arbeitsspeicher, im `sessionStorage` des Tabs und nur nach Zustimmung im `localStorage`. «Daten löschen» leert beide Speicher.
- Keine Antworten in URLs, keine Requests, die von Antworten abhängen, keine SignalR-Verbindung (Abschnitt 1).
- Ein E2E-Test füllt den Fragebogen mit eindeutigen Testwerten aus und zeichnet alle Requests auf (URLs, Header, Bodys, WebSocket-Frames). Er prüft: kein Testwert im Verkehr, keine SignalR-Verbindung, nur Requests an den eigenen Origin.
- Statistik: Nur die Ereignisse `started` und `completed` mit Steuerjahr, serverseitig als Tageszähler aufsummiert. Keine IDs, keine Cookies.
- Security-Header setzt die App ab Task 0.2 selbst als Middleware:
  - Content-Security-Policy ohne externe Quellen, mit dem, was Blazor WebAssembly braucht (z. B. `'wasm-unsafe-eval'`); Inline-Skripte nur mit Hash oder Nonce
  - `X-Content-Type-Options`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `frame-ancestors 'none'`
  - HSTS in Produktion
- Rate-Limiting in ASP.NET Core für Feedback und Statistik. Hinter Caddy mit Forwarded Headers. Die IP-Adresse dient nur im Arbeitsspeicher zur Begrenzung und wird nicht gespeichert.
- Caddy übernimmt nur TLS und Reverse Proxy, ohne Access-Logs mit IP-Adressen.
- Feedback lesen und als erledigt markieren nur per CLI im Container (`feedback list`, `feedback done`). Es gibt keinen Admin-Bereich.
- Datenschutzerklärung nach revDSG (Schweiz), Hosting idealerweise in der Schweiz.

## 7. UI und Texte

- Mobile zuerst, eine Spalte, grosse Bedienelemente.
- Bär als freundliches, eigenes Maskottchen (eigene Illustration, kein fremdes Bildmaterial), aber zurückhaltend: Es geht um Vertrauen.
- Farbwelt bewusst anders als die Steuerverwaltung des Kantons Bern (kein Rot-Schwarz-Wappenstil).
- Tonalität: Du-Form, einfache Sprache, Fachbegriffe beim ersten Auftreten erklärt.
- Komponenten: Fragekarte, Themenwahl, Fortschrittsbalken, Ergebniskarte je Abzug (aufklappbar, mit Zeilen je Person bzw. Kind), Vergleich Kanton/Bund mit dem Vermerk «Kanton und Bund unterschiedlich», Beleg-Checkliste, Checkliste Geschäftsaufwand für Selbständige, Hinweisbox «keine Steuerberatung».
- CHF-Beträge in fester Schreibweise (z. B. «1'234.50»), unabhängig von der Spracheinstellung des Browsers.

## 8. Konfiguration (`.env`)

```
POSTGRES_DB=taxbear
POSTGRES_USER=taxbear
POSTGRES_PASSWORD=
ConnectionStrings__Default=Host=db;Database=taxbear;Username=taxbear;Password=...
DB_HOST_PORT=5433                    # Port der DB auf 127.0.0.1 für die lokale Entwicklung
WEB_HOST_PORT=8080                   # Port der App auf 127.0.0.1
TAXBEAR_PUBLIC_YEAR=2026
TAXBEAR_SHOW_UNVERIFIED=false        # true nur lokal
```

`dotnet run` ausserhalb von Docker holt die Verbindung aus den User Secrets von `TaxBear.Web` (nur in Development) und nutzt die Compose-DB auf `127.0.0.1:${DB_HOST_PORT}`; der Befehl steht im README. Fehlt die Verbindung, bricht `web` beim Start mit einer klaren Meldung ab.

Mit zwei Steuerjahren reicht `TAXBEAR_PUBLIC_YEAR` mit einem einzigen Jahr nicht mehr. Wie die App die angebotenen Jahre bestimmt (z. B. aus dem Status in `catalog/<jahr>/catalog.yaml`), legt Task 1.9 fest und passt dabei `.env.example` an.

## 9. Vorbereitung auf Spec 002 (Unternehmen, Premium)

Spec 001 baut nichts davon, trifft aber diese Annahmen, damit später kein Umbau nötig ist:

- Steuerhoheit und Steuerjahr sind überall Parameter, nie fest verdrahtet.
- Der Katalog kennt ein Feld `taxpayer_kind` (heute nur `natural_person`; Selbständige gehören dazu). Spec 002 betrifft juristische Personen.
- Regeln, Fragen und Parameter sind pro Katalog gruppiert, sodass ein zweiter Katalog (`legal_person`) daneben bestehen kann.
- Die Web-App trennt öffentliche Seiten und interaktive Bereiche so, dass später ein angemeldeter Bereich dazukommen kann (ASP.NET Core Identity oder externer Anbieter, Entscheid in Spec 002).
- Code, der im Browser läuft, ist öffentlich einsehbar (heruntergeladene DLLs). Kostenpflichtige Logik aus Spec 002 müsste auf dem Server laufen.

## 10. Risiken

| Risiko | Massnahme |
|---|---|
| Falsche Beträge oder Bedingungen | Parameter und Abzugsangaben mit Quelle und Verifizierung, Verifizierung verfällt bei Änderung, Fallbeispiele von Sandro mit Abdeckungsregel, Fachperson vor Livegang, Feedback-Funktion |
| Grosser Umfang (Selbständige, alle Familienkonstellationen, volle Berechnung) | Eigene Tasks je Bereich, Qualität vor Termin, Abzüge erst öffentlich, wenn sie vollständig verifiziert sind |
| Haftung | Deutliche Hinweise, keine verbindlichen Formulierungen, Impressum mit Kontakt, Methodik-Seite |
| Verwechslung mit offiziellem Angebot | Eigenes Design, klare Absenderangabe, nur Links auf offizielle Seiten |
| Wegleitung 2026 erscheint spät oder ändert Details | Katalog als Entwurf führen, Abgleich als eigener Task, `published`-Status pro Steuerjahr |
| Zwei Steuerjahre verdoppeln die Prüfarbeit | 2026 hat Vorrang; Werte 2027 erst, wenn der Katalog 2026 steht (Task 1.11); ein Abzug erscheint erst, wenn er für sein Jahr vollständig verifiziert ist |
| Quellen 2027 erscheinen spät (Wegleitung 2027 erst nach dem Steuerjahr) | Vermerk «gemäss Wegleitung 2026»; Werte ohne Quelle 2027 bleiben leer; Abgleich als eigener Task (7.5) |
| Nutzerinnen verwechseln die Steuerjahre | Steuerjahr in Auswertung und Checkliste (AK-3.4, AK-4.2) |
| Quelldateien werden im Folgejahr ersetzt | SHA-256, Kopie ausserhalb des Repos, Web-Archiv-Link |
| Blazor-WebAssembly-Ladezeit | Trimming, komprimierte Assets, kein AOT, Preloading, Static SSR für Inhaltsseiten, Ladeanzeige; Messung ab Task 0.2, ab Task 1.9 mit den Katalogen aller Steuerjahre |
| Trimming bricht Code nur im Release-Build | Keine Reflection in Domain und Client, Source-Generator, E2E gegen den Docker-Stack |
| Content-Security-Policy blockiert Blazor | Header ab Task 0.2 in der App, E2E prüft sie mit |
| Missbrauch der öffentlichen API | Rate-Limiting, Grössenbegrenzung, keine personenbezogenen Daten gespeichert |
| `gh` nutzt Sandros GitHub-Konto, der Branch-Schutz unterscheidet nicht zwischen Sandro und Claude | Pull Request und grüne CI für `main` auch für Admins verlangen; dass nur Sandro merged, bleibt eine Regel in CLAUDE.md |

## 11. Entscheidungsprotokoll

| Datum | Entscheidung | Grund |
|---|---|---|
| 2026-12-09 | Blazor Web App mit WebAssembly für Fragebogen und Auswertung | Antworten bleiben im Browser; starkes Datenschutzargument |
| 2026-12-09 | Regeln in C#, Beträge als Parameter im YAML-Katalog | Logik testbar und typisiert, Beträge pro Jahr ohne Codeänderung |
| 2026-12-09 | YAML im Git als Quelle der Wahrheit, Postgres als Laufzeitkopie (Laufzeitkopie ersetzt, siehe unten) | Fachliche Änderungen sind im Pull Request reviewbar |
| 2026-12-09 | Keine Steuerberechnung in Version 1 | Hoher Aufwand (Tarife, Gemeinden), hohes Fehler- und Haftungsrisiko |
| 2026-12-09 | Kein MAUI | Web-App reicht für die Demo, eine Codebasis |
| 2026-12-09 | Zielgruppe: alle Zivilstände inkl. unverheirateter Eltern und geteilter Obhut, Selbständige, Rentner und Nichterwerbstätige, Quellenbesteuerte mit ordentlicher Steuererklärung. Nicht dabei: unterjährige Steuerpflicht | Entscheid Sandro (Review Spec 0.1) |
| 2026-12-09 | Selbständige: private Abzüge, Vorsorge und Sozialversicherungsbeiträge mit Berechnung; Geschäftsaufwand als Checkliste ohne Beträge | Entscheid Sandro; die Beträge des Geschäftsaufwands kommen aus der Buchhaltung |
| 2026-12-09 | Volle Berechnung der abziehbaren Beträge, auch für einkommensabhängige und automatische Abzüge; Einkommenszahlen wie Nettolohn und Reineinkommen werden optional erfragt | Entscheid Sandro |
| 2026-12-09 | In Version 1 auch: Schicht- und Nachtarbeit, behinderungsbedingte Kosten, Unterkunft und Heimfahrten beim Wochenaufenthalt, Vermögensabzüge des Kantons | Entscheid Sandro |
| 2026-12-09 | Ort in der Steuererklärung und Ziffer der Veranlagungsverfügung werden getrennt beschriftet angezeigt | Die Tabelle «Abzüge 2026 auf einen Blick» nennt Ziffern der Veranlagungsverfügung (Fussnote 1); Entscheid Sandro |
| 2026-12-09 | «Automatisch» nur, wo die Quelle es so ausweist. Kinderabzug und Alleinstehendenabzug sind selbst geltend zu machen | Fussnote 2 der Quelle; Entscheid Sandro |
| 2026-12-09 | Verifizierung pro Abzug (Bedingungen, Texte, Belege, Ziffern, Quellen) und pro Parameter. Ein teilweise verifizierter Abzug wird nicht angezeigt. Die Verifizierung verfällt, wenn sich Wert, Quelle oder Fundstelle ändern | Abzüge ohne Parameter wären sonst ungeprüft sichtbar; geänderte Werte dürfen nicht verifiziert bleiben |
| 2026-12-09 | Quellen archivieren: SHA-256, Kopie ausserhalb des öffentlichen Repos, Web-Archiv-Link | Dateinamen ohne Jahr werden im Folgejahr ersetzt |
| 2026-12-09 | Katalog nicht in Postgres: Der Server liest die YAML-Dateien aus dem Image. Ersetzt die Laufzeitkopie in Postgres; Postgres nur für Feedback und Tageszähler | Jede Katalogänderung braucht ohnehin ein neues Image; eine Kopie brächte nur Import-Logik und Abweichungsrisiko |
| 2026-12-09 | Security-Header und Rate-Limiting in der App ab Task 0.2; Caddy nur für TLS | Die CSP muss früh mit Blazor getestet werden; Standard-Caddy hat kein Rate-Limiting |
| 2026-12-09 | Fortschritt ohne Zustimmung im sessionStorage des Tabs, mit Zustimmung im localStorage | Entscheid Sandro; Reloads und verworfene Tabs auf Mobilgeräten |
| 2026-12-09 | Feedback nur per CLI, kein Admin-Bereich | Entscheid Sandro; keine Admin-Secrets nötig |
| 2026-12-09 | Repo vorerst öffentlich, Lizenz MIT, `main` geschützt | Entscheid Sandro |
| 2026-12-09 | Lokale DB auf 127.0.0.1:5433 | Port 5432 ist auf dem Entwicklungsrechner durch eine lokale PostgreSQL-Installation belegt |
| 2026-12-09 | Kein Umfang gekürzt, Qualität vor Termin | Entscheid Sandro |
| 2026-12-09 | Messgrössen: Fragekarten statt Fragen (AK-2.4), Fragebogen bedienbar unter 5 s, axe ohne Befunde «critical» und «serious» | Empfehlung Claude, von Sandro freigegeben |
| 2026-12-09 | Fragebogen, Auswertung und Checkliste als eine interaktive Seite; Prerendering nur als Ladezustand; kein Lazy Loading abhängig von Antworten | Ein statischer Router baut Komponenten bei jedem Seitenwechsel neu auf; Requests dürfen keine Antworten verraten |
| 2026-12-09 | Fallbeispiele laufen in `dotnet test`, nicht in `catalog validate` | Tests gehören nicht ins Image |
| 2026-12-09 | Mindestens 30 Fallbeispiele mit Abdeckungsregel; Personas 3 und 4 und ein Referenzfall ergänzt, Nina mit Schichtdienst | Grösserer Umfang; Vorschlag Claude, von Sandro bestätigt |
| 2026-12-09 | Tests mit xUnit v3 (Version 4) auf der Microsoft Testing Platform; `dotnet test` läuft über `global.json` im MTP-Modus | Standard von xUnit 4, VSTest gibt es unter .NET 10 nur noch über Sonderpakete. Findet ein Testprojekt keine Tests, scheitert der Lauf (Exitcode 8), statt still grün zu bleiben. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | `tests/TaxBear.E2E` liegt nicht in der Solution | `dotnet build`, `dotnet test` und `dotnet format` laufen an der Wurzel ohne E2E, `dotnet test tests/TaxBear.E2E` startet die E2E-Tests gezielt. Im MTP-Modus liesse sich E2E in der Solution nur mit einem zusätzlichen Schalter beim Aufruf ausnehmen (im Probeprojekt geprüft). Die CI prüft das Format von E2E separat (Task 0.4). Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | Architekturtests ab Task 0.1 statt 2.1, verteilt auf die Testprojekte | Sie schützen die Abhängigkeiten ab dem ersten Code; im MTP-Modus braucht jedes Testprojekt mindestens einen Test. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | PostgreSQL 19 statt 17, Image `postgres:19-trixie`, Volume auf `/var/lib/postgresql` | Entscheid Sandro (Task 0.2). Das Tag fixiert Haupt- und Debian-Version: Ein Wechsel der Basis (andere Sortierregeln der glibc) kommt nicht unbemerkt mit, Patch-Updates schon. Ab Version 18 legt das offizielle Image die Daten unter `/var/lib/postgresql/<version>/docker` ab, das Volume hängt deshalb eine Ebene höher |
| 2026-12-09 | Content-Security-Policy mit einer Nonce pro Request für die Import-Map von Blazor, ohne `'unsafe-inline'` und `'unsafe-eval'`. In Development nur als `Content-Security-Policy-Report-Only` | Der Inhalt der Import-Map ändert sich mit jedem Build, ein fester Hash bräche. In Development blockiert eine strikte CSP den Browser-Refresh von `dotnet watch`; Report-Only zeigt Verstösse trotzdem in der Konsole. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | Docker-Healthcheck über den CLI-Befehl `healthcheck` der App: `dotnet TaxBear.Web.dll healthcheck` ruft `/health` auf und liefert den Exitcode | Das Laufzeit-Image enthält weder curl noch wget, und es soll kein Zusatzwerkzeug dazukommen. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | E2E mit dem Paket `Microsoft.Playwright` und eigener Fixture statt `Microsoft.Playwright.Xunit.v3`; Chromium wird über die API von Playwright installiert | Für das Integrationspaket ist keine Verträglichkeit mit xUnit 4 dokumentiert; die API braucht kein PowerShell 7. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-09 | Host-Port von `web` über `WEB_HOST_PORT` in `.env`, Standard 8080 | Auf dem Entwicklungsrechner belegt ein anderes Projekt Port 8080, lokal läuft TaxBear deshalb auf 8081. Die E2E-Tests lesen den Port aus `.env`. Entscheid Sandro |
| 2026-12-09 | Client ohne `InvariantGlobalization`: ICU bleibt | A/B-Messung in Task 0.2 (Bedingungen wie die Baseline in Abschnitt 1), Fragebogen direkt bis bedienbar im Median: mit ICU 4.15, 4.01 und 4.19 s bei 2.27 MB, invariant 4.10 und 3.87 s bei 2.10 MB. Der Gewinn von rund 0.15 s entspricht den 0.17 MB weniger Daten und liegt im Bereich der Streuung; beide Varianten bleiben unter 5 s. Ohne ICU gibt es nur die invariante Kultur: Die vorbereitete französische Version liesse sich nur über Umwege (`PredefinedCulturesOnly`) einstellen, und Vergleiche und Sortierung wären nicht sprachgerecht. Vorschlag Claude nach der von Sandro freigegebenen Messung, von Sandro bestätigt |
| 2026-12-09 | Texte der Platzhalterseiten aus Task 0.2 (Startseite, Fragebogen, Fehlerseiten) vorerst direkt in den Razor-Dateien statt in Ressourcen | Die Seiten sind Platzhalter, ihre Texte werden mit den echten Inhalten ersetzt (Fragebogen in Task 3.2, Startseite und Rechtliches in Task 5.1). Die Ressourcen für Deutsch und das vorbereitete Französisch entstehen mit diesen Tasks, damit sie gleich die passende Struktur bekommen. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Dritte Tabelle `data_protection_keys` in der ersten Migration: Die Schlüssel von ASP.NET Core Data Protection liegen in Postgres (Paket `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`), der Anwendungsname ist fest `TaxBear` | Im Container gingen die Schlüssel mit jedem neuen Container verloren (Warnung im Log seit Task 0.2); Antiforgery-Token wären nach jedem Deployment ungültig. Die Schlüssel liegen unverschlüsselt in der DB, wie vorher im Dateisystem des Containers. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Tests der App (`TaxBear.Web.Tests`) laufen gegen echtes PostgreSQL in einem eigenen Container (Testcontainers, Image aus `docker-compose.yml`), jede App-Instanz mit eigener Datenbank. `dotnet test` braucht deshalb Docker | Die App migriert beim Start, auch im Test. Ein Ersatz wie SQLite oder In-Memory prüft weder die Typen noch die Check-Constraints von Postgres. Getrennt von den Daten der Compose-DB und ohne das Passwort aus `.env`. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | `dotnet run` holt `ConnectionStrings:Default` aus den User Secrets von `TaxBear.Web` (nur in Development) und verbindet sich mit der Compose-DB auf `127.0.0.1:5433`; der Befehl dazu steht im README | Kein Secret im Repo und keine zusätzliche Datei im Projektordner. Das DB-Passwort steht dafür ein zweites Mal auf dem Rechner, ausserhalb des Repos. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | CI läuft bei Pull Requests auf `main`, bei jedem Push auf `main` und auf Wunsch manuell, nicht bei jedem Push auf beliebige Branches | Ein Push auf einen Task-Branch mit offenem PR liefe sonst doppelt; der Lauf des PR prüft denselben Stand. CLAUDE.md, Abschnitt «CI», angepasst. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | E2E-Tests ab Task 0.4 in der CI: Sicherheit (CSP), Zustand und Tastatur sind Pflicht. Die Ladezeitmessung läuft mit, bricht die CI aber nicht ab; ihr Bericht steht in der Zusammenfassung des Laufs | Sie finden Fehler, die nur im Browser gegen den Stack sichtbar werden, etwa die fehlende `blazor.web.js` in Task 0.2. Messwerte vom Runner sind nicht mit lokalen vergleichbar. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Actions per Commit-SHA fixiert; im Repo sind nur Actions von GitHub erlaubt, und das Fixieren per SHA ist Pflicht. Dependabot schlägt einmal im Monat in einem gesammelten PR Updates für die Actions vor. Runner fest auf `ubuntu-26.04` | Öffentliches Repo: Ein verschobenes Tag kann keinen fremden Code in die CI bringen. Ohne Dependabot veralten die fixierten Stände unbemerkt. Ein Wechsel des Runner-Images kommt nicht unbemerkt, wie beim Postgres-Tag. Dependabot steht nicht in spec.md: Entscheid Sandro |
| 2026-12-10 | Branch-Schutz für `main`: Die Checks «Build und Tests» und «Docker-Stack» sind Pflicht und an GitHub Actions gebunden; der Branch muss vor dem Merge auf dem Stand von `main` sein | Die CI prüft genau den Stand, der gemergt wird, und kein anderer Dienst kann die Checks als grün melden. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Quellen für 2026 freigegeben (Task 1.1): neben «Abzüge 2026 auf einen Blick» und der Wegleitung 2025 des Kantons die ESTV-Unterlagen (Rundschreiben 215, Wegleitung zu Formular 2a für 2026, Kreisschreiben 18a, 30, 11a und 42, Merkblätter N 1/2007 und A 1995 «Geschäftliche Betriebe»), die Merkblätter 12 und 6 des Kantons, Info und Antragsformular zur nachträglichen ordentlichen Veranlagung, sechs TaxInfo-Seiten sowie DBG, BVV 3 und StG. Weitere Quellen legt Claude in den Tasks 1.2 bis 1.4 einzeln vor | Bundesquellen und Quellen, die nicht in plan.md stehen, brauchen Sandros Freigabe (CLAUDE.md). Entscheid Sandro |
| 2026-12-10 | Quellenregister `catalog/<jahr>/sources.yaml`: je Quelle ID, Titel, Herausgeber, Steuerhoheiten, Art, URL, Fassung, Abrufdatum, Medientyp, Grösse, SHA-256, Archivdatei, Web-Archiv-Link und Themen, ohne Werte und ohne Verifizierungen. Ob Parameter und Abzüge per ID auf das Register verweisen, statt URL und Prüfsumme zu wiederholen, entscheidet Task 1.5 | Abweichung von Abschnitt 3, der die Quellenangaben nur in den Parametern vorsieht. Eine Quelle dient vielen Parametern; Prüfsumme, Archivdatei und Web-Archiv werden so an einer Stelle gepflegt. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Archiv in `../TaxBear-quellen/<jahr>/`: Die Dateien heissen wie die ID der Quelle, `SHA256SUMS` erlaubt die Prüfung mit `sha256sum -c`. Ein Test prüft Archiv und Register gegeneinander; er läuft nur lokal (Ordner über `TAXBEAR_SOURCES_DIR`) und gilt in der CI als übersprungen | Das Archiv bleibt ausserhalb des öffentlichen Repos, Abweichungen fallen trotzdem sofort auf. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Web-Archiv: Verwendet wird ein Snapshot des Internet Archive, dessen Originaldaten byte-gleich mit der archivierten Datei sind. Fehlt er, legt Claude über «Save Page Now» einen an; übermittelt wird nur die URL der Quelle. Klappt beides nicht, bleibt der Link leer, mit Vermerk | Ein Link belegt nur dann etwas, wenn er genau die geprüfte Fassung zeigt. Entscheid Sandro |
| 2026-12-10 | TaxInfo der Steuerverwaltung: nur Seiten, die ohne Login erreichbar sind, immer mit Fassungsdatum und nur dort, wo Wegleitung oder Merkblatt nicht ausreichen. Archiviert wird die HTML-Seite | Die Startseite von TaxInfo nennt es «für den internen Gebrauch der Mitarbeitenden»; die öffentlich erreichbaren Seiten zeigen aber die Praxis der Steuerverwaltung, mit Fassungsdatum. Entscheid Sandro |
| 2026-12-10 | Gesetzestexte (DBG, StG, BVV 3) als Rechtsgrundlage neben den Unterlagen der Verwaltung, jeweils in der Fassung, die am 1. Januar 2026 in Kraft war: DBG «Stand am 1. Januar 2026», StG Version in Kraft vom 1.1. bis 31.12.2026, BVV 3 «Stand am 1. Januar 2025» (in Kraft bis 31.5.2027) | Die Unterlagen der Verwaltung stützen sich darauf, die BVV 3 regelt die Einkäufe in die Säule 3a. Die DBG-Fassung vom 2. September 2026 ergänzt im deutschen Text nur Fussnoten zu einer Berichtigung, die laut Fussnote nur den italienischen Text betrifft (AS 2026 448). Gesetzestexte: Entscheid Sandro; Wahl der Fassung: Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Bis die Wegleitung 2026 erscheint, gilt die Wegleitung 2025 (Datei mit dem Jahr im Pfad). Die Wegleitung 2026 archiviert Claude nach ihrem Erscheinen in einem eigenen PR | Die Datei unter «aktuelles Steuerjahr» wird ersetzt; heute ist sie byte-gleich mit der Wegleitung 2025. Entscheid Sandro |
| 2026-12-10 | Label `fachlich` auch für PRs, die die Auswahl der Quellen ändern, erstmals für Task 1.1 | Die Auswahl der Quellen ist eine fachliche Entscheidung. Entscheid Sandro |
| 2026-12-10 | Für 2026 gilt das Kreisschreiben Nr. 11 der ESTV vom 31. August 2005 (Krankheits- und Unfallkosten sowie behinderungsbedingte Kosten), nicht Nr. 11a vom 26. Mai 2026 | Nr. 11a gelangt laut seiner Ziffer 7 erst ab der Steuerperiode 2027 zur Anwendung und kommt mit dem Katalog 2027 dazu. Entscheid Sandro |
| 2026-12-10 | Version 1 umfasst die Steuerjahre 2026 und 2027: 2027 kommt als zweiter Katalog dazu, der Katalog 2026 hat Vorrang (Task 1.1b) | TaxBear geht frühestens 2027 online. Dann haben viele die Steuererklärung 2026 schon eingereicht; der Katalog 2027 hilft bei der Planung während 2027 und bei der Steuererklärung 2028. Entscheid Sandro |
| 2026-12-10 | Den Katalog 2027 zeigt die App schon während 2027, sobald seine Angaben mit Quellen verifiziert sind, die für 2027 gelten. Bis die Wegleitung 2027 erscheint, steht beim Ort in der Steuererklärung «gemäss Wegleitung 2026». Der Katalog 2026 wird wie bisher erst nach dem Abgleich mit der Wegleitung 2026 veröffentlicht (Task 7.1) | Die Wegleitung eines Steuerjahrs erscheint erst im Folgejahr; ohne den Vermerk wäre der Katalog 2027 erst Anfang 2028 nutzbar. Entscheid Sandro |
| 2026-12-10 | Ein Katalog nutzt nur Quellen, die für sein Steuerjahr gelten. Werte des Vorjahrs sind nie Platzhalter; fehlt eine Quelle, bleibt der Wert leer und der Abzug für dieses Jahr ausgeblendet. Quellen ohne Jahr (z. B. Kreisschreiben, Merkblätter, Gesetze) gelten, solange sie in Kraft sind | Konkretisiert die Regel «keine plausiblen Annahmen» aus CLAUDE.md für mehrere Steuerjahre. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Reihenfolge für 2027: Task 1.1b hält den Umfang fest, archiviert die Quellen 2027, die es schon gibt, und vergleicht DBG, StG und BVV 3 mit den Fassungen 2026. Die Tasks 1.2 bis 1.4 halten je Abzug auch fest, was sich 2027 ändert. Parameter und Abzugsangaben 2027 folgen erst, wenn der Katalog 2026 steht (Task 1.11) | Änderungen, die mehr als Beträge betreffen, brauchen Regeln in C# und sollen früh bekannt sein. Entscheid Sandro |
| 2026-12-10 | Der Client lädt die Kataloge aller angebotenen Steuerjahre, unabhängig von der Jahreswahl | Ein Request nur für das gewählte Jahr würde die Wahl verraten; keine Requests, die von Antworten abhängen (Abschnitt 1). Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Quellen für 2027 freigegeben (Task 1.1b): StG in der Fassung ab 1.1.2027, «Überblick Abzüge 2027» von TaxInfo, die TaxInfo-Seiten «Steuergesetzrevision 2027» und «Ausgleich der kalten Progression», DBG in der Fassung ab 1.1.2027, Rundschreiben 220 und Kreisschreiben 11a der ESTV, die BVV 3 in den beiden Fassungen, die 2027 gelten, und «Beträge gültig ab dem 1. Januar 2027» des BSV. Quellen ohne Jahr aus dem Register 2026 übernimmt Task 1.10, nachdem geprüft ist, dass sie 2027 noch gelten | Bundesquellen und Quellen, die nicht in plan.md stehen, brauchen Sandros Freigabe (CLAUDE.md). Entscheid Sandro |
| 2026-12-10 | Fallbeispiele 2027 nach derselben Regel wie 2026: mindestens 30, Abdeckung je Steuerhoheit. Claude übernimmt die Profile aus 2026; die erwarteten Werte leitet Sandro mit den Quellen 2027 her | Gleiche Qualität für beide Jahre. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Neue Tasks bekommen eine Nummer mit Buchstaben (1.1b) oder die nächste freie Nummer ihrer Phase; bestehende Nummern bleiben. Wartet ein Task auf eine Quelle, die noch nicht erschienen ist, geht es mit dem nächsten offenen Task weiter | Verweise in Protokoll, Pull Requests und Code bleiben gültig; wann eine Quelle erscheint, lässt sich nicht planen. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Der neue Abzug vom Vermögen für Alleinstehende beim Kanton (StG Art. 64 Abs. 1 Bst. c, ab 2027) gehört zum Umfang 2027 und erscheint beim allgemeinen Abzug | «Abzüge 2027 auf einen Blick» führt ihn in der Zeile «Allgemeiner Abzug (Alleinstehende)»; Vermögensabzüge des Kantons sind seit dem 2026-12-09 im Umfang. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Auswertung und Checkliste nennen das Steuerjahr (AK-3.4, AK-4.2); angeboten wird nur ein Steuerjahr, dessen Katalog veröffentlicht ist (AK-1.2) | Mit zwei Steuerjahren muss klar sein, wofür eine Auswertung gilt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Für Task 1.2 kommen ins Register 2026: Berufskostenverordnung des Kantons Bern (BKV, BSG 661.312.56), Berufskostenverordnung des EFD (SR 642.118.1), BVG (SR 831.40) sowie die TaxInfo-Seiten «Berufliche Vorsorge», «Krankheits- und Unfallkosten» und «Aufenthalt in einem Alters- oder Pflegeheim» | Rechtsgrundlagen und Praxis für Pauschalen und Bedingungen bei Berufskosten, Einkauf in die Pensionskasse, Ernährungskosten und Heimkosten; Übersicht und Wegleitung reichen dafür nicht. Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Unregelmässige Arbeitszeit beim Kanton: Es gilt die Bedingung der BKV (Art. 8 Abs. 5: beide Hauptmahlzeiten nicht zur üblichen Zeit zu Hause), nicht die der Wegleitung 2025 (S. 180: eine der beiden). Wer nur eine Hauptmahlzeit auswärts einnimmt, erhält «Bitte prüfen» mit Hinweis auf die Abweichung. Abgleich mit der Wegleitung 2026, sobald sie erscheint | Die Verordnung ist die Rechtsgrundlage und stimmt mit dem Bund überein; die Wegleitung weicht davon ab. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Unterkunft beim Wochenaufenthalt: Bedingung nach BKV Art. 12 Abs. 3 (ortsübliche Kosten für ein Zimmer); geht es um ein Studio oder eine Einzimmerwohnung (Wegleitung 2025, S. 181), erhält die Person «Bitte prüfen» mit Hinweis auf die Abweichung | Wie oben; auch der Bund lässt nur ein Zimmer zu. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Die Ziffer der Veranlagungsverfügung steht nur bei Abzügen, für die eine Quelle sie nennt (heute «Abzüge 2026 auf einen Blick» bzw. «Abzüge 2027 auf einen Blick»); sonst bleibt sie leer | AK-3.2 («soweit die Quellen sie nennen»). Die Ziffern des Papierformulars sehen ähnlich aus; sie als Ziffern der Verfügung zu übernehmen, wäre eine Annahme. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Der Ort in der Steuererklärung nennt den Abschnitt in TaxMe-Online und die Ziffer des Papierformulars, beide mit Seite der Wegleitung | Die meisten füllen TaxMe-Online aus; die Ziffer hilft beim Papierformular. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Abgrenzung der Tasks 1.2 bis 1.4: Unterstützungsabzug und die Zuschläge zum Versicherungsabzug je Kind oder unterstützte Person gehören zu Task 1.3; periodische Beiträge an die 2. Säule und die Säule 3a für Selbständige zu Task 1.4; alle automatisch gewährten Abzüge (inkl. Abzug für Verheiratete und Zweiverdienerabzug mit dem Abzug für Mitarbeit) zu Task 1.2 | Jeder Abzug wird genau einmal beschrieben. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Die Kosten der Verwaltung des Privatvermögens durch Dritte (StG Art. 37, DBG Art. 32 Abs. 1) gehören nicht zu Version 1; sie stehen in spec.md unter «Offene Fragen» | Sie stehen in den Quellen, aber nicht in spec.md, Abschnitt 5. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Die Angaben je Abzug (Tasks 1.2 bis 1.4) stehen in einer eigenen Datei `specs/001-taxbear-np-bern/abzuege.md` statt in plan.md, Abschnitt 4; plan.md, tasks.md und CLAUDE.md verweisen darauf. Abweichung vom Wortlaut der Tasks 1.2 bis 1.4 | plan.md würde mit den Tasks 1.2 bis 1.4 etwa doppelt so lang; die Liste ist die Arbeitsgrundlage für die Tasks 1.6 bis 1.8. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Ort in der Steuererklärung in `abzuege.md`: Abschnitt nach der Gliederung der Wegleitung 2025 («Kapitel > Unterkapitel») und Ziffer des Papierformulars, je mit Seite, statt eines Abschnitts in TaxMe-Online | Die Quellen nennen die Abschnitte von TaxMe-Online nicht; TaxInfo verweist in derselben Form auf die Wegleitung. Vorschlag Claude, von Sandro bestätigt (`abzuege.md`, Frage 1) |
| 2026-12-10 | Fragen 1 bis 11 aus `abzuege.md` (Task 1.2) wie empfohlen entschieden; die Entscheide stehen dort je Frage. Die Fragen 2, 5 und 10 klärt Task 1.3, den Ort bei Frage 4 die Wegleitung 2026 | Von Sandro bestätigt |
| 2026-12-10 | Ort in TaxMe-Online je Abzug als eigener Task am Schluss (Task 7.6). Sandro prüft, ob er noch Zugang zu TaxMe-Online hat; die Anforderung kommt mit dem Task in spec.md | Öffentliche Quellen nennen die Pfade nicht: Die Wegleitung 2025 nennt einen Pfad nur bei Kostenüberschüssen von Grundstücken (S. 167), der Leitfaden zum Online-Ausfüllen zeigt die Navigation nur als Bildschirmfoto der Übersicht. TaxMe-Online braucht ein Login, steht aber allen Steuerpflichtigen im Kanton Bern offen; die Pfade sind kein internes Wissen im Sinn der Leitplanken. Von Sandro entschieden |
| 2026-12-10 | Für den Teil Familie (Task 1.3) kommen sechs TaxInfo-Seiten ins Register 2026: Abzug für Alleinstehende mit eigenem Haushalt, auswärtige Ausbildung, Konkubinat, Unterstützungsabzug, Versicherungsabzug und berufsorientierte Aus- und Weiterbildung (`be-taxinfo-alleinstehende`, `be-taxinfo-auswaertige-ausbildung`, `be-taxinfo-konkubinat`, `be-taxinfo-unterstuetzung`, `be-taxinfo-versicherungsabzug`, `be-taxinfo-weiterbildung`) | Sie präzisieren die Regeln der Wegleitung und von Merkblatt 12 für diese Abzüge; für die Fragen 2 und 5 aus Task 1.2 verweist die Wegleitung selbst auf TaxInfo (S. 188 und 194). Vorschlag Claude, von Sandro freigegeben |
| 2026-12-10 | Gliederung des Teils Familie in `abzuege.md`: Unterhaltsbeiträge als zwei Abzüge (an den Ehegatten; Kinderalimente, beide Formular 5, Ziffer 5.1); die Zuschläge zum Versicherungsabzug im bestehenden Eintrag (Abschnitt C); der Zuschlag je Kind im Abzug für Alleinstehende; Verheiratetentarif, Elterntarif und Steuerermässigung je Kind als «nicht im Umfang» | Bedingungen und Fristen der beiden Unterhaltsbeiträge unterscheiden sich; der Versicherungsabzug hat einen gemeinsamen Höchstbetrag; die Übersicht 2026 führt den Zuschlag je Kind beim Abzug für Alleinstehende; Tarife sind keine Abzüge, und TaxBear rechnet keine Steuer (Hinweis in der Auswertung: spec.md, Offene Fragen). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Bezahlte Leibrenten und dauernde Lasten (StG Art. 38 Abs. 1 Bst. b, DBG Art. 33 Abs. 1 Bst. b) gehören nicht zu Version 1; sie stehen in spec.md unter «Offene Fragen» | Sie stehen in Formular 5, Ziffer 5.1, neben den Unterhaltsbeiträgen, aber nicht in spec.md, Abschnitt 5. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-10 | Fragen 12 bis 18 aus `abzuege.md` (Task 1.3) und die neuen Empfehlungen zu den Fragen 2, 5 und 10 wie empfohlen entschieden; die Entscheide stehen dort je Frage. Kernpunkte: Wo das Kreisschreiben Nr. 30 von den bernischen Quellen abweicht, zeigt TaxBear beim Bund «Bitte prüfen»; im Jahr einer Altersgrenze rechnet TaxBear nicht tagesgenau; beim Kanton gilt der feste Versicherungsabzug auch ohne Vorsorge als Mindestbetrag; der Kinder-Haushaltsabzug folgt Merkblatt 12; die TaxInfo-Seiten zu Ausbildungskosten volljähriger Kinder kommen mit Task 1.4 zur Freigabe | Von Sandro bestätigt |
| 2026-12-11 | Für den Teil Selbständige (Task 1.4) kommen ins Register 2026: die Abschreibungsverordnung des Kantons (`be-abv`) und 15 TaxInfo-Seiten zu Säule 3a, selbständiger Erwerbstätigkeit, Spesen, Sofortabschreibungen, Abschreibungen bei Abweichung von Handels- und Steuerbilanz, Rückstellungen, Delkredere, Verlustvortrag, Privatanteilen an Versicherungsprämien und an Beratungskosten, Leasing, Aufbewahrungspflicht, Bussen sowie zu Ausbildungskosten im Studium und in der Berufslehre und zur Zweitausbildung (Frage 16 aus Task 1.3) | Die Wegleitung 2025 verweist für den Geschäftsaufwand auf die AbV und auf TaxInfo (S. 34–62). Entscheid Sandro |
| 2026-12-11 | Sozialversicherungsbeiträge Selbständiger rechnet TaxBear nicht aus. Die Auswertung zeigt sie als Geschäftsaufwand mit dem Hinweis, dass die Ausgleichskasse sie festlegt. «Mit Berechnung» gilt für Selbständige nur beim Höchstbetrag der Säule 3a nach dem Erwerbseinkommen (Abschnitt 3, Regelmodell) | Die Beiträge folgen aus dem AHV-Recht und den Verfügungen der Ausgleichskasse, nicht aus Quellen der Steuerverwaltung oder der ESTV. Abweichung vom Plan. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Land- und Forstwirtschaft (Formular 10) gehört nicht zu Version 1. TaxBear zeigt Landwirtinnen und Landwirten einen Hinweis auf die Wegleitung; spec.md führt das unter «Offene Fragen» | Eigene Regeln und Merkblätter (WL 2025, ab S. 68); keine Persona. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Personengesellschaften: private Abzüge und Vorsorge wie bei Einzelunternehmen; die Checkliste weist nur darauf hin, dass der Geschäftsaufwand in die Buchhaltung und Steuererklärung der Gesellschaft gehört | Personengesellschaften (Kollektiv-, Kommandit- und einfache Gesellschaften) füllen eine eigene Steuererklärung aus (WL 2025, S. 34). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Arbeitsraum in der eigenen Wohnung kommt nur mit öffentlicher Quelle in die Checkliste, sonst als Frage an Sandro. Liquidationsgewinne, Umstrukturierungen, Kryptowährungen und Photovoltaik kommen nicht in die Checkliste | Die Checkliste nennt typische Posten (spec.md, AK-3.5); die übrigen Themen betreffen besondere Vorgänge. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Merkblatt N 1/2007 der ESTV gilt auch für den Kanton; im Register steht es neu bei Kanton und Bund | Die Wegleitung 2025 erlaubt die Ansätze des Merkblatts anstelle des Marktwerts (S. 41, 54 und 57). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Zwei Notizen im Register 2026 (`be-taxinfo-berufliche-vorsorge`, `ch-bvg`) nennen die Sperrfrist nach einem Einkauf nicht mehr als Zahl | Fristen gehören als Parameter mit Quelle in die Parameterdateien, nicht in Notizen (CLAUDE.md, Fachliche Korrektheit). Korrektur Claude |
| 2026-12-11 | Fragen 19 bis 22 aus `abzuege.md` (Task 1.4) wie empfohlen entschieden; die Entscheide stehen dort je Frage. Kernpunkte: Der Hinweis zu den Sozialversicherungsbeiträgen Selbständiger sagt nur, was die Steuerquellen sagen, und nennt die Ausgleichskasse nicht (ersetzt diesen Teil des Eintrags vom 2026-12-11 zu den Sozialversicherungsbeiträgen); der Arbeitsraum in der eigenen Wohnung wird kein eigener Posten; eine gemeinsame Checkliste für Kanton und Bund, Posten, zu denen nur Quellen des Kantons etwas sagen, mit Vermerk; Stichtag des ersten Geschäftsabschlusses, Umsatzgrenze der vereinfachten Buchhaltung, Aufbewahrungsfrist und Anzahl Jahre des Verlustvortrags werden Parameter mit Quelle und nach der Verifizierung angezeigt, Sätze und Ansätze nicht. AK-3.5 nennt diese vier Werte neu als Ausnahme von «ohne Beträge» | Keine Quelle im Register nennt die Ausgleichskasse (WL 2025, S. 47: Personalaufwand); keine öffentliche Quelle regelt den Arbeitsraum Selbständiger; die vier Werte bestimmen, ob eine Regel gilt. Von Sandro bestätigt |
| 2026-12-11 | Parameter und Abzüge verweisen per ID auf das Quellenregister des eigenen Steuerjahrs (`source: be-abzuege-2026`) und nennen dazu die Fundstelle (`locator`). Abrufdatum, Prüfsumme, Archivdatei und Web-Archiv-Link stehen nur im Register; der Lader löst sie auf. Ersetzt im Beispiel von Abschnitt 3 die Felder `source` (URL), `source_sha256`, `archive_url` und `retrieved` und entscheidet die offene Frage vom 2026-12-10 | Eine Quelle dient vielen Parametern; Prüfsumme und Archiv werden an einer Stelle gepflegt. AK-6.1 bleibt erfüllt, weil jede Angabe über die ID zu Abrufdatum und Prüfsumme führt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Fingerprint einer Verifizierung: SHA-256 über eine feste JSON-Form aus Art des Eintrags (Parameter oder Abzug), Steuerjahr, Steuerhoheit (bei Parametern), dem ganzen Eintrag ohne `verified` sowie ID, URL und SHA-256 jeder verwendeten Quelle aus dem Register. Schlüssel sind sortiert, leere Felder fallen weg, Zahlen stehen ohne überflüssige Nullen. Strenger als Abschnitt 3, der acht Felder nennt | Jede Änderung am Eintrag oder an einer seiner Quellen macht die Verifizierung ungültig, auch das Kopieren in ein anderes Steuerjahr oder zu einer anderen Steuerhoheit. Neue optionale Felder ändern bestehende Fingerprints nicht, solange sie leer sind. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | JSON-Schemas nach Draft 7 in `catalog/schemas/`: `catalog`, `parameters`, `deductions`, `questions`, zusätzlich `sources` für das Register und `common` für gemeinsame Teile. Geprüft wird mit LateApexEarlySpeed.Json.Schema (BSD-3-Clause). Die Schemas verwenden `anyOf`, `oneOf` und `not` nicht; Fehler unter `if` filtert der Lader heraus; ein Test prüft die erlaubten Schlüsselwörter | JsonSchema.Net verlangt für die Binärpakete laut Vereinbarung im Paket eine Gebühr von Nutzern mit Umsatz ab 10'000 USD pro Jahr (relevant für Spec 002); NJsonSchema prüft `if/then` nicht. Die gewählte Bibliothek erkennt gültig und ungültig richtig, listet aber auch Fehler aus Zweigen von `anyOf`, `oneOf`, `not` und `if`, die nicht zählen (Probe vom 2026-12-11). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Katalogdateien werden nach YAML 1.2 (Core Schema) gelesen: ein Dokument je Datei, keine Anker, Aliase und Tags, doppelte Schlüssel sind Fehler, Datumsangaben bleiben Text | Eindeutige Typen für Schema und Fingerprint; Kurzformen wie `no` werden nicht zu `false`. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Die Katalogdateien kommen ins Build-Output von `TaxBear.Web` und ins Image (`/app/catalog`). `catalog validate` läuft in der CI als Schritt im Job «Build und Tests» und gegen das gebaute Image im Job «Docker-Stack» | CLAUDE.md sieht `docker compose run --rm --no-deps web catalog validate` vor; die Namen der Pflicht-Checks bleiben. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Die Prüfungen des Quellenregisters ziehen aus den Tests in den Lader (`TaxBear.Catalog`), damit `catalog validate` sie ausführt; die Archivtests bleiben lokal in den Tests | Eine Prüfung an einer Stelle, auch im Image. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Feldnamen des Antwortmodells in Fragen und Bedingungen sowie Regel-IDs prüft `catalog validate` erst ab Task 2.1 bzw. 3.1; Task 1.5 prüft Form, Parameter, Quellen, Eindeutigkeit und Zyklen | Die Registry der Felder und die Regeln entstehen erst in Phase 2. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Einheiten und Arten der Parameter über Abschnitt 3 hinaus: Einheiten `CHF_per_week`, `hours`, `days`, `minutes_per_day`, `decibel`, `calendar_year` und `month_day` (Tag und Monat), Arten `duration`, `count` und `date`. Weitere kommen bei Bedarf mit den Tasks 1.6 bis 1.8 | Die Parameternamen in `abzuege.md` brauchen sie. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Meldungen von `catalog validate` und `catalog fingerprint` auf Deutsch | Sandro liest sie bei der Verifizierung; die Registerprüfungen meldeten schon bisher auf Deutsch. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Bedingungen in `questions.yaml` mit Operatoren in snake_case wie die übrigen Schlüssel im Katalog (`equals`, `in`, `greater_than`, `less_than`, `exists`, `any`, `count`, `and`, `or`, `not`). Zahlenvergleiche (`greater_than`, `less_than`) nur mit Parameterreferenz (`be:schluessel`), `equals` nur mit Text oder Ja/Nein, `count` mit einer Parameterreferenz oder der Zahl 2 («mehr als eins», z. B. «mindestens zwei Kinder»); jede andere Anzahl nur als Parameter mit Quelle | Einheitliche Schreibweise; Vergleichswerte aus dem Steuerrecht gelangen so nicht als Zahl in eine Bedingung (Abschnitt 3, Fragen), und der Lader setzt das selbst durch: Eine Anzahl wie «ab dem dritten Kind» kann eine Grenze aus dem Steuerrecht sein. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Werte, die für 2026 nur in der Wegleitung 2025 stehen, bleiben im Katalog 2026 leer: Arbeitstage bei ganzjähriger Vollzeit, zeitlicher Mehraufwand mit dem öffentlichen Verkehr und Unterbruch zwischen zwei Arbeitseinsätzen (Fahrkosten) sowie der Privatanteil EDV beim Kanton. Die Parameter verweisen auf ihre Fundstelle in der Wegleitung 2025; den Wert trägt ein eigener PR aus der Wegleitung 2026 nach. Bis dahin fehlen Fahrkosten, auswärtige Verpflegung, Wochenaufenthalt und übrige Berufskosten 2026 in der öffentlichen App ganz, auch beim Bund, weil ein Abzug nur mit allen Parametern für Kanton und Bund erscheint (AK-6.2); im Entwicklungsmodus sind sie sichtbar. Korrigiert am selben Tag, von Sandro bestätigt: Der Plan nannte zuerst nur den Kanton | AK-6.5 und CLAUDE.md: Werte des Vorjahrs sind nie Platzhalter. Beispiel: Den Kilometeransatz für Autos nennt die Wegleitung 2025 tiefer als die Übersicht 2026 und die EFD-Verordnung. Die öffentliche Demo kommt frühestens 2027, die Wegleitung 2026 voraussichtlich vorher. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Aufteilung der Tasks 1.6 bis 1.8 nach ganzen Einträgen: Task 1.6 erfasst die Einträge der Abschnitte A bis H von `abzuege.md` vollständig, auch die Zuschläge zum Versicherungsabzug (je Kind, beim Bund auch je unterstützte Person), den Zuschlag je Kind beim Abzug für kleine bis mittlere Einkommen, ihre Aufteilung bei getrennt veranlagten Eltern und die Zeilen «Selbständige» dieser Einträge. Task 1.7 erfasst die Abschnitte I bis K, Task 1.8 Abschnitt L und «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen» | Sandro verifiziert einen Eintrag als Ganzes; eine Ergänzung in einem späteren Task würde seine Verifizierung ungültig machen. Weicht von der Aufteilung in `abzuege.md` (Abschnitt «Übersicht») ab. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Werte aus Parametern stehen in Texten der Abzüge nur als Platzhalter `{be:schluessel}` bzw. `{ch:schluessel}`, nie als Zahl. `catalog validate` prüft jeden Text: Der Platzhalter nennt eine Steuerhoheit des Abzugs und der Angabe, der Parameter steht beim Abzug für diese Steuerhoheit unter `parameters`, und geschweifte Klammern gibt es nur in Platzhaltern. Die Anzeige setzt den Wert nach seiner Einheit ein (Phase 4). Erweitert das Katalogformat aus Task 1.5 | AK-6.1: Jeder angezeigte Wert stammt aus einem Parameter, und ein neues Steuerjahr braucht nur neue Parameter. Hat ein Parameter keinen Wert, ist der Text unvollständig, und der Abzug bleibt ausgeblendet. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Quelle eines Parameters: das Gesetz oder die Verordnung in der Fassung des Steuerjahrs, wo sie den Wert wörtlich nennen (StG, DBG, EFD-Verordnung, BVV 3, BVG); sonst die Übersicht des Kantons, TaxInfo, ein Kreisschreiben oder die Wegleitung 2a. Nennt die Übersicht den Wert auch, steht ihre Zeile als Gegenprobe in `note` | Gesetz und Verordnung sind massgebend, die Übersicht fasst sie zusammen. Beim Abgleich für 2026 stimmen alle Werte überein. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Die Texte für Nutzer der Abzüge aus Task 1.6 prüft Sandro im Pull Request, bevor er verifiziert; der Plan nannte die Grundsätze und ein Beispiel statt aller Texte im Wortlaut | Zwanzig Einträge sprengen den Plan, und die Verifizierung prüft die Texte ohnehin. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Der Parameter zur Pflegestufe heisst `behinderung.pflegestufe_ohne_behinderung_bis` und nennt die höchste Stufe ohne Behinderung, wie TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» (Ziffer 2), statt `behinderung.pflegestufe_ab` aus `abzuege.md`. Dafür gibt es die Einheit `level` (Stufe), nach der Regel für weitere Einheiten vom selben Tag | TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim» (Fassung vom 30.10.2025) ist die neuere Quelle und behandelt das Heim selbst; TaxInfo «Behinderungsbedingte Kosten» (Fassung vom 18.07.2024), Ziffer 2.1, nennt übereinstimmend «ab Pflegestufe 4» und dient als Gegenprobe. Korrigiert am selben Tag, von Sandro bestätigt: Die erste Begründung nannte als Quelle für «ab Pflegestufe 4» nur die Wegleitung 2025. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Parameternamen weichen in zwei Punkten von `abzuege.md` ab: Der Einkauf in die Säule 3a nutzt für seinen Höchstbetrag direkt `saeule3a.max_mit_pk` statt eines eigenen Parameters `saeule3a_einkauf.max_je_jahr`. Die Pauschalen für Lebenshaltungskosten im Heim heissen `behinderung.heim_lebenshaltung_eine_person` und `behinderung.heim_lebenshaltung_beide_ehegatten` statt `…_alleinstehend` und `…_ehepaar` | `abzuege.md` nennt `saeule3a_einkauf.max_je_jahr` selbst einen «Verweis auf `saeule3a.max_mit_pk`»: BVV 3 Art. 7a Abs. 2 und TaxInfo «Beiträge an die Säule 3a», Ziffer 3, begrenzen den Einkauf auf den kleinen Beitrag; ein zweiter Parameter mit demselben Wert könnte auseinanderlaufen. Die Heim-Pauschalen folgen TaxInfo (Entscheid zu Frage 7): Der tiefere Betrag gilt für Alleinstehende und für Ehepaare, bei denen nur eine Person als behindert gilt. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Anzeige der Platzhalter: Der Wert erscheint mit seiner Einheit, z. B. «CHF 7'000», «3 %», «1 Stunde», «20 Jahre», «60 Minuten pro Tag» oder «41 dB»; bei `count`, `level` und `calendar_year` nur die Zahl. Die Texte aus Task 1.6 sind auf diese Formen hin formuliert; Phase 4 setzt sie um (Abschnitt 3, Parameter). Erst nach dem Schreiben der Texte festgehalten | Ohne feste Form lassen sich die Texte nicht durchgehend grammatisch richtig schreiben, und Phase 4 müsste sie umformulieren. Präzisiert den Entscheid zu den Platzhaltern vom selben Tag. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Zwei Einträge nennen einen Parameter mehr als `abzuege.md`: «Krankheits- und Unfallkosten» beim Kanton `behinderung.pflegestufe_ohne_behinderung_bis` für die Abgrenzung der Heimkosten, «Säule 3a: Einkauf» `saeule3a.jahre_nach_referenzalter` für die Frist nach dem Referenzalter. `abzuege.md` ist nachgeführt. Erst nach der Umsetzung festgehalten | Die Bedingungen nennen diese Werte (TaxInfo «Aufenthalt in einem Alters- oder Pflegeheim», Ziffer 2; BVV 3 Art. 7a Abs. 5 mit Art. 7 Abs. 3), und ein Platzhalter verlangt den Parameter beim Abzug. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Abschnitt I von `abzuege.md` (Familie: Grundsätze und Zuordnung) wird kein eigener Eintrag im Katalog. Stichtag, Zuordnung bei getrennt veranlagten Eltern und das Jahr der Volljährigkeit stehen als Bedingungen und Texte für «Bitte prüfen» bei den Abzügen, die sie betreffen | Abschnitt I enthält keinen eigenen Abzug; Sandro verifiziert die Angaben zusammen mit dem Abzug, für den sie gelten. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Altersgrenzen (Art `age_limit`) erscheinen in Texten nur als Zahl, damit die Texte den Wortlaut der Quelle übernehmen, z. B. «das {…}. Altersjahr noch nicht vollendet», «bis zum {…}. Geburtstag» oder «{…} Jahre». Auf den Platzhalter einer Altersgrenze folgt ein Punkt oder «Jahre»; ein Test prüft das. Der Text zur Weiterbildung aus Task 1.6 lautet deshalb «das {…}. Lebensjahr vollendet» wie StG Art. 38 Abs. 1 Bst. n und DBG Art. 33 Abs. 1 Bst. j | Zwei Stellen in TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten» («bis zum 14. Lebensjahr», Ziffer 4.2; «vor dem 4. Altersjahr», Ziffern 4.8 und 5.1) lassen offen, ob das Jahr vor oder nach dem Geburtstag gemeint ist; eine Umschreibung in «Jahre alt» wäre genauer als die Quelle. Ergänzt den Entscheid zur Anzeige der Platzhalter vom selben Tag. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Das Merkblatt 12 des Kantons ist Quelle für Werte, die weder Gesetz noch Übersicht nennen: die Grenzen für Einkommen und Vermögen volljähriger Kinder (Ziffer 3) und beim Kanton die Volljährigkeit (Ziffer 3, «18. Geburtstag»; beim Bund die Wegleitung 2a). Ergänzt die Regel zur Quelle eines Parameters vom selben Tag, die Merkblätter nicht nannte | Das Merkblatt 12 ist die einzige Quelle im Register, die diese Grenzen für Kanton und Bund nennt; TaxInfo «Auswärtige Ausbildung bzw. zusätzliche Ausbildungskosten», Ziffer 1, nennt dieselben Werte und dient als Gegenprobe. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Werte aus Merkblatt 12 und TaxInfo gelten auch beim Bund, wenn das Register die Quelle für Kanton und Bund führt und das Kreisschreiben Nr. 30 keinen Wert nennt: Anteil bei Nanny und Au-pair und bei der Ferienbetreuung (Kinderdrittbetreuung), Grenzen für volljährige Kinder (Kinderabzug) und für die Bedürftigkeit (Unterstützungsabzug). Wo das Kreisschreiben Nr. 30 abweicht, zeigt TaxBear beim Bund «Bitte prüfen» (Entscheid zu Frage 12 in `abzuege.md`) | Merkblatt 12 und TaxInfo gelten für die bernische Steuererklärung und unterscheiden meist nicht zwischen Kanton und Bund; TaxInfo «Unterstützungsbedürftige erwerbsunfähige Personen» nennt die Voraussetzungen ausdrücklich für beide. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Die Texte für Nutzer der Abzüge aus den Tasks 1.7 und 1.8 prüft Sandro wie in Task 1.6 im Pull Request, bevor er verifiziert | Der Plan nennt die Werte, die Grundsätze und ein Beispiel; alle Texte im Wortlaut sprengen ihn. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Zwei Parameternamen weichen von `abzuege.md` ab, damit der Name keine Lesart festlegt, die die Quelle offenlässt: `kinderdrittbetreuung.alter_unter` statt `kinderdrittbetreuung.alter_max` (StG und DBG: Kind, das «das 14. Altersjahr noch nicht vollendet hat»; TaxInfo: «unter 14 Jahre alt») und `ausbildungskosten.keine_verpflegung_bis_lebensjahr` statt `ausbildungskosten.verpflegung_ab_alter` (TaxInfo: «bis zum 14. Lebensjahr … grundsätzlich keine Kosten für auswärtige Verpflegung»). `abzuege.md` ist nachgeführt | «alter_max» liesse sich als «bis und mit diesem Alter» lesen, «ab_alter» als «ab diesem Geburtstag»; beides sagen die Quellen so nicht. Wie der Entscheid zur Pflegestufe vom selben Tag. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Kinderabzug ohne Kinderalimente bei alleiniger elterlicher Sorge, wenn das Kind beim anderen Elternteil lebt: Die Wegleitung 2025 (S. 21) und das Merkblatt 12, Ziffer 3, geben ihn dem Elternteil mit der elterlichen Sorge, die Tabelle in Ziffer 14.1 des Merkblatts in getrennten Haushalten dem Elternteil, bei dem das Kind lebt. TaxBear zeigt in diesem Fall «Bitte prüfen» mit Hinweis auf beide Stellen (`abzuege.md`, Frage 23) | Beim Erfassen des Teils Familie gefunden. Meist ist es derselbe Elternteil; nur im Ausnahmefall widersprechen sich die Quellen. Wie die Entscheide zu den Fragen 12, 17 und 18. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Posten einer Checkliste können Einzelangaben haben (`details`): Angaben wie die Bedingungen, mit Text, auf Wunsch eigenen Steuerhoheiten und Quellen mit Fundstelle. Der Posten behält Titel, einen kurzen Text mit Quellen und die Belege. `catalog validate` prüft Einzelangaben wie Bedingungen (Steuerhoheiten, Quellen, Platzhalter) | Mehrere Posten der Checkliste Geschäftsaufwand bestehen aus mehreren Angaben mit verschiedenen Quellen, z. B. die Abschreibungen aus sechs. In einem einzigen Text verlöre jede Angabe ihre eigene Quelle, und der Vermerk aus Frage 21 liesse sich nicht je Angabe setzen. Ergänzt das Format aus Task 1.5; die Kennungen der Posten bleiben wie in `abzuege.md`. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Vermerk aus Frage 21: Eine Angabe der Checkliste, die sich nur auf Quellen des Kantons stützt, gilt nur für den Kanton (`jurisdictions: [be]`); die App zeigt sie in der gemeinsamen Checkliste mit Vermerk. Für die Einträge aus Task 1.8 prüft ein Test, dass jede Angabe für jede Steuerhoheit, für die sie gilt, mindestens eine Quelle nennt, die das Register für diese Steuerhoheit führt | So ist der Vermerk im Katalog sichtbar und prüfbar, ohne neues Feld, und gleich gelöst wie in den Tasks 1.6 und 1.7. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Stichtag des ersten Geschäftsabschlusses und Umsatzgrenze der vereinfachten Buchhaltung stehen für 2026 nur in der Wegleitung 2025 (S. 36 und 38) und bleiben im Katalog 2026 leer, wie die Werte im Entscheid vom 2026-12-11 zu Task 1.6. StG Art. 171 Abs. 2 Bst. b und DBG Art. 125 Abs. 2 Bst. b verweisen für die vereinfachte Buchführung auf Art. 957 Abs. 2 OR; das OR kommt nicht ins Register. Bis zur Wegleitung 2026 fehlt die Checkliste Geschäftsaufwand in der öffentlichen App (AK-6.2) | AK-6.5 und CLAUDE.md: Werte des Vorjahrs sind nie Platzhalter. Mit der Wegleitung 2026 ändert sich ohnehin der Ort aller Einträge. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Fünf Angaben beim Abzug Säule 3a (Task 1.6) gelten für Kanton und Bund, stützen sich aber nur auf das Kreisschreiben Nr. 18a der ESTV, das das Register nur für den Bund führt. Neuer Task 1.8b: je Angabe eine Quelle des Kantons suchen oder die Angabe auf den Bund beschränken; danach prüft `catalog validate` die Regel aus dem Entscheid zum Vermerk für alle Einträge | Beim Planen von Task 1.8 gefunden. Immer nur ein Task (CLAUDE.md); Task 1.8 ändert die Säule 3a nicht. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Der Posten «Verluste» der Checkliste Geschäftsaufwand hat zwei Einzelangaben mehr als `abzuege.md`, Posten 17: die Verrechnung mit Sanierungsleistungen Dritter für Kanton und Bund (StG Art. 35 Abs. 3; DBG Art. 31 Abs. 2) und, nur für den Kanton, Verluste aus der Veräusserung von Grundstücken des Geschäftsvermögens (StG Art. 35 Abs. 4; TaxInfo «Verlustvortrag …», Ziffer 3). `abzuege.md` ist entsprechend ergänzt | `abzuege.md` zitiert für den Posten die ganzen Artikel StG Art. 35 und DBG Art. 31 und TaxInfo, Ziffern 1 bis 4; die beiden Angaben übernehmen deren Wortlaut. Beim Abgleich in Task 1.8 gefunden. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Säule 3a (Task 1.8b): Von den fünf Angaben, die sich nur auf das Kreisschreiben Nr. 18a stützten, erhalten zwei eine Quelle des Kantons. «Nur im Steuerjahr tatsächlich einbezahlte Beiträge, während der Erwerbstätigkeit»: TaxInfo «Beiträge an die Säule 3a», Ziffer 4.1 (Pensionierung; Beispiele «sofern Einzahlung bis …»), und BVV 3 Art. 7 Abs. 1. «Quellenbesteuerte über die nachträgliche ordentliche Veranlagung»: Info «Nachträgliche ordentliche Veranlagung (NOV)», S. 1, «NOV auf Antrag». Drei gelten nur für den Bund: Mitarbeit im Beruf oder Betrieb des Ehegatten, IV-Rente mit Erwerbseinkommen, Einzahlung Selbständiger bis Ende des Kalenderjahres | Keine Quelle des Kantons im Register nennt die drei. Das Kreisschreiben Nr. 18a gilt laut Kopf nur für die direkte Bundessteuer und die Verrechnungssteuer; TaxInfo erwähnt es unter «Grundsätze», sagt aber nicht, dass der Kanton es anwendet. «Im Steuerjahr» steht in TaxInfo nur in den Beispielen von Ziffer 4.1; das reicht als Quelle. Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | `catalog validate` prüft bei allen Einträgen, dass jede Angabe (Bedingung, Beleg, Posten, Einzelangabe und Beleg eines Postens) für jede ihrer Steuerhoheiten mindestens eine Quelle nennt, die das Register für diese Steuerhoheit führt. Ist eine Quelle unbekannt oder gilt sie für keine Steuerhoheit der Angabe, bleibt es bei der bisherigen Meldung. Ort in der Steuererklärung und Ziffer der Veranlagungsverfügung behalten ihre Regeln aus Task 1.5. Der Test aus Task 1.8 für drei Einträge entfällt | Setzt den Entscheid zum Vermerk aus Frage 21 für den ganzen Katalog durch (Task 1.8b). Vorschlag Claude, von Sandro bestätigt |
| 2026-12-11 | Neuer Task 1.8c vor Task 1.9: Der Katalog kennzeichnet die belegten Unterschiede zwischen Kanton und Bund (in `abzuege.md` je Abzug unter «Unterschiede Kanton und Bund»); nur sie lösen den Vermerk «Kanton und Bund unterschiedlich» aus (AK-3.3). Angaben, die nur die Quellen einer Steuerhoheit nennen, zeigt die App mit einem Vermerk wie bei Frage 21. Der Task kommt vor der Verifizierung der Abzüge | Der Katalog unterscheidet bisher nicht zwischen einem belegten Unterschied und einer Angabe, die nur in den Quellen einer Steuerhoheit steht. Bei der Säule 3a fehlen beim Kanton so vier Bedingungen, obwohl `abzuege.md` keine Unterschiede nennt und die BVV 3 für beide gilt; die App würde den Vermerk zeigen. Beim Planen von Task 1.8b gefunden. Vorschlag Claude, von Sandro bestätigt |
