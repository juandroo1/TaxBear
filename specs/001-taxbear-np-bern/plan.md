# Plan 001 – TaxBear: Privatpersonen Kanton Bern

Bezieht sich auf: `spec.md` Version 0.1

## 1. Architektur

```
Browser
 └─ Blazor WebAssembly (TaxBear.Web.Client)
      ├─ Fragebogen (Fragen aus dem Katalog, Bedingungen auswerten)
      ├─ Regel-Engine (TaxBear.Domain, läuft im Browser)
      ├─ Auswertung, Checkliste, Druckansicht
      └─ optional: Fortschritt in localStorage
        │  GET /api/catalog/2026   (Fragen, Abzugs-Metadaten, verifizierte Parameter)
        │  POST /api/feedback      (nur Text + Regel-ID)
        │  POST /api/stats/event   (nur «gestartet» / «abgeschlossen»)
        ▼
ASP.NET Core (TaxBear.Web)
 ├─ statische Seiten (Start, Methodik, Impressum, Datenschutz) per Static SSR
 ├─ Katalog-API (gecacht)
 ├─ Feedback- und Statistik-API (Rate-Limiting)
 ├─ /health
 └─ CLI-Befehle: catalog validate | catalog import | feedback list
        │
        ▼
PostgreSQL (Katalog, Feedback, Tageszähler; später Konten für Spec 002)

catalog/2026/*.yaml (im Git, Quelle der Wahrheit) ──import──► PostgreSQL
```

Begründung: Die Antworten bleiben im Browser, weil Fragebogen und Regeln als WebAssembly laufen. Der Server liefert nur den öffentlichen Katalog. Die Regeln sind trotzdem normaler, testbarer C#-Code.

## 2. Tech-Stack

| Bereich | Wahl | Begründung |
|---|---|---|
| Plattform | .NET 10 (LTS) | Kernkompetenz |
| UI | Blazor Web App: Static SSR für Inhaltsseiten, Interactive WebAssembly für Fragebogen und Auswertung | Datenschutz (Antworten bleiben im Browser), gute SEO für Inhaltsseiten |
| Styling | Eigenes CSS mit Design-Tokens, keine externen Fonts oder CDNs | Keine Drittanbieter, volle Kontrolle |
| Datenbank | PostgreSQL 17 mit EF Core (Npgsql) | Wie vorgegeben; bereit für Konten in Spec 002 |
| Katalogdateien | YAML (YamlDotNet) mit JSON-Schema-Validierung | Lesbar und reviewbar im Pull Request |
| Tests | xUnit, bUnit (Komponenten), Playwright für .NET (E2E), Deque axe über Playwright (Barrierefreiheit) | |
| Betrieb | Docker Compose, Caddy als Reverse Proxy mit TLS (Produktion) | Einfach, ein Server reicht für die Demo |

MAUI ist nicht vorgesehen: Eine App-Store-Version bringt für die Demo keinen Mehrwert. Die Web-App wird als PWA installierbar gemacht (offene Frage, falls gewünscht).

## 3. Regelmodell

### Antworten
`TaxpayerProfile` ist ein typisiertes Modell der Antworten, z. B. Zivilstand, Kinder (Alter, Betreuung, auswärtige Ausbildung), Erwerbssituation pro Person (unselbständig, Pensionskasse ja/nein, Nebenerwerb), Arbeitsweg (Verkehrsmittel, Distanz, Arbeitstage), Verpflegung, Weiterbildung, 3a, PK-Einkauf, Versicherungsprämien, Krankheitskosten, Spenden, Parteibeiträge, Unterstützung, Unterhaltsbeiträge, Schuldzinsen. Alle Beträge optional (`decimal?`).

### Regeln
```csharp
public interface IDeductionRule
{
    string Id { get; }                     // z. B. "fahrkosten"
    DeductionResult Evaluate(TaxpayerProfile profile, TaxYearParameters p);
}

public sealed record DeductionResult(
    string RuleId,
    Applicability Status,                  // Likely | NeedsCheck | Automatic | NextYearTip | NotApplicable
    JurisdictionAmount Canton,             // Maximal- bzw. abziehbarer Betrag, Berechnungsweg
    JurisdictionAmount Federal,
    IReadOnlyList<string> OpenQuestions,   // für «Bitte prüfen»
    IReadOnlyList<string> ParameterKeys);  // für Quellenangaben
```

- Eine Regel pro Abzug, rein funktional, ohne Zugriff auf Infrastruktur.
- Beträge kommen ausschliesslich aus `TaxYearParameters` (geladen aus dem Katalog), Schlüssel wie `be.2026.fahrkosten.max` oder `ch.2026.fahrkosten.max`.
- Steuerhoheiten: `BE` (Kantons- und Gemeindesteuern) und `CH` (direkte Bundessteuer). Kirchensteuer und Gemeinde spielen für die Abzüge keine Rolle.
- Verheiratete: Regeln, die pro Person gelten (z. B. Berufskosten, 3a), werden pro Person ausgewertet und in der Auswertung pro Person ausgewiesen.

### Fragen
- `questions.yaml`: ID, Typ (ja/nein, Auswahl, Zahl, Betrag, Liste z. B. für Kinder), Texte, Hilfetext, Zielfeld im `TaxpayerProfile`, Bedingung für die Anzeige.
- Bedingungen sind strukturiert (`equals`, `in`, `greaterThan`, `and`, `or`, `not` auf Profilfelder), keine frei auswertbaren Ausdrücke.
- `catalog validate` prüft: Jede Frage zielt auf ein existierendes Feld, jede Bedingung referenziert gültige Felder, jede Regel hat alle nötigen Fragen, kein Zyklus.

### Parameter
```yaml
- key: be.2026.fahrkosten.max
  value: 0            # Platzhalter, Wert aus der Quelle übernehmen
  unit: CHF
  source: https://…/info-unterjaehrige_de.pdf
  locator: "Abzüge 2026 auf einen Blick, Ziffer 6.1"
  retrieved: 2026-12-09
  verified_by: null   # setzt nur Sandro, z. B. "sandro 2026-12-12"
```

## 4. Katalog Steuerjahr 2026

Quellen (in Task 1.1 abrufen und als Referenz im Repo verlinken):
- Steuerverwaltung des Kantons Bern: «Abzüge 2026 auf einen Blick» (Kanton und Bund nebeneinander), z. B. in der Information für unterjährige Steuerpflicht: https://www.sv.fin.be.ch/content/dam/sv_fin/dokumente/de/info_10minuten/info-unterjaehrige_de.pdf
- Wegleitung natürliche Personen (2026 sobald publiziert, bis dahin 2025): https://www.wegleitung.sv.fin.be.ch
- ESTV: Abzüge, Ansätze und Tarife direkte Bundessteuer, Rundschreiben zum Steuerjahr 2026: https://www.estv.admin.ch/de/abzuege-ansaetze-tarife-direkte-bundessteuer
- ESTV: Höchstabzüge Säule 3a und Informationen zum 3a-Einkauf ab 2026

| Ziffer (BE) | Abzug | Art |
|---|---|---|
| 1.1 | Säule 3a mit / ohne Pensionskasse; Nachzahlung (Einkauf 3a) ab 2026 | selbst |
| – | Einkäufe in die Pensionskasse | selbst |
| 1.2 | Abzug für Alleinstehende mit eigenem Haushalt (+ je Kind) | automatisch |
| 2.1 | Zweiverdienerabzug | automatisch |
| 2.1 | Kinderabzug | automatisch (Kinder angeben) |
| 2.1 | Kinderdrittbetreuungskosten | selbst |
| 2.1 | Auswärtige Ausbildung je Kind (nur Kanton) | selbst |
| 4.2 | Versicherungsabzug (Prämien, Sparzinsen) | selbst |
| 4.4 | Mitgliederbeiträge und Zuwendungen an politische Parteien | selbst |
| 5.2 | Unterstützungsabzug | selbst |
| 5.3 | Vergabungen | selbst |
| 5.4 | Selbst getragene Krankheits- und Unfallkosten | selbst |
| 6.1 | Fahrkosten (öV, Velo/E-Bike/Mofa, Auto, Motorrad) | selbst |
| 6.2 | Auswärtige Verpflegung | selbst |
| 6.3 | Verpflegung bei auswärtigem Wochenaufenthalt | selbst |
| 6.4 | Übrige Berufskosten | selbst (Pauschale) |
| 6.5 | Berufskosten Nebenerwerb | selbst |
| 6.6 | Berufsorientierte Aus- und Weiterbildung | selbst |
| – | Unterhaltsbeiträge | selbst |
| – | Private Schuldzinsen | selbst |
| – | Allgemeiner Abzug, Abzug für Verheiratete, Abzug für kleine bis mittlere Einkommen | automatisch |

Die Ziffern mit «–» und alle Beträge werden in Task 1.1 aus der Wegleitung bestimmt. Beträge werden nicht aus dieser Tabelle, sondern direkt aus den Quellen übernommen.

### Fallbeispiele
- `tests/cases/2026/*.yaml`: Profil + erwartete Ergebnisse (Status und Beträge je Regel und Steuerhoheit) + Begründung mit Fundstelle.
- Sandro leitet die erwarteten Werte selbst aus der Wegleitung her. Claude darf Fallbeispiele vorschlagen und Profile erfassen, aber keine erwarteten Werte festlegen.
- Mindestens 20 Fälle, darunter die Personas aus spec.md, Grenzfälle (Höchstbeträge genau erreicht, Selbstbehalt Krankheitskosten knapp über/unter der Grenze, Verheiratete mit einem und zwei Einkommen, Alleinerziehende, Nebenerwerb).

## 5. Datenmodell (PostgreSQL)

```
tax_years        (year pk, status: draft|published, published_at)
parameters       (year, key, jurisdiction, value numeric, unit, source, locator,
                  retrieved date, verified_by, verified_at, pk(year, key))
deductions       (year, rule_id, ziffer_be, title, summary, documents jsonb,
                  source, pk(year, rule_id))
questions        (year, question_id, definition jsonb, sort_order, pk(year, question_id))
feedback         (id uuid pk, created_at, year, rule_id null, kind: wrong|missing|other,
                  message text, status: new|done)
daily_stats      (day date, year, started int, completed int, pk(day, year))
```

- `catalog import` ersetzt den Katalog eines Steuerjahrs transaktional aus den YAML-Dateien. Die DB ist eine Kopie des Git-Stands, nicht umgekehrt.
- Die Katalog-API liefert nur Parameter mit `verified_by` und blendet Regeln mit fehlenden verifizierten Parametern aus (AK-6.2).
- Feedback: Freitext begrenzt (1'000 Zeichen), kein Speichern von IP-Adresse oder User-Agent.

## 6. Datenschutz und Sicherheit

- Antworten werden nur im WebAssembly-Client verarbeitet. Ein E2E-Test zeichnet alle Requests während eines Durchlaufs auf und prüft, dass keine Antwortwerte enthalten sind.
- `localStorage` nur nach Zustimmung, mit sichtbarem «Daten löschen».
- Statistik: Nur die Ereignisse `started` und `completed` mit Steuerjahr, serverseitig als Tageszähler aufsummiert. Keine IDs, keine Cookies.
- Security-Header: Content-Security-Policy ohne externe Quellen, `X-Content-Type-Options`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, HSTS (Produktion).
- Rate-Limiting (ASP.NET Core) für Feedback und Statistik.
- Feedback-Ansicht nur per CLI im Container oder über einen per Basic Auth und IP geschützten Admin-Pfad (Entscheid in Task 5.2).
- Datenschutzerklärung nach revDSG (Schweiz), Hosting idealerweise in der Schweiz.

## 7. UI und Texte

- Mobile zuerst, eine Spalte, grosse Bedienelemente.
- Bär als freundliches, eigenes Maskottchen (eigene Illustration, kein fremdes Bildmaterial), aber zurückhaltend: Es geht um Vertrauen.
- Farbwelt bewusst anders als die Steuerverwaltung des Kantons Bern (kein Rot-Schwarz-Wappenstil).
- Tonalität: Du-Form, einfache Sprache, Fachbegriffe beim ersten Auftreten erklärt.
- Komponenten: Fragekarte, Fortschrittsbalken, Ergebniskarte je Abzug (aufklappbar), Vergleich Kanton/Bund, Beleg-Checkliste, Hinweisbox «keine Steuerberatung».

## 8. Konfiguration (`.env`)

```
POSTGRES_DB=taxbear
POSTGRES_USER=taxbear
POSTGRES_PASSWORD=
ConnectionStrings__Default=Host=db;Database=taxbear;Username=taxbear;Password=...
TAXBEAR_PUBLIC_YEAR=2026
TAXBEAR_SHOW_UNVERIFIED=false        # true nur lokal
TAXBEAR_ADMIN_USER=
TAXBEAR_ADMIN_PASSWORD=
```

## 9. Vorbereitung auf Spec 002 (Unternehmen, Premium)

Spec 001 baut nichts davon, trifft aber diese Annahmen, damit später kein Umbau nötig ist:
- Steuerhoheit und Steuerjahr sind überall Parameter, nie fest verdrahtet.
- Der Katalog kennt ein Feld `taxpayer_kind` (heute nur `natural_person`).
- Regeln, Fragen und Parameter sind pro Katalog gruppiert, sodass ein zweiter Katalog (`legal_person`) daneben bestehen kann.
- Die Web-App trennt öffentliche Seiten und interaktive Bereiche so, dass später ein angemeldeter Bereich dazukommen kann (ASP.NET Core Identity oder externer Anbieter, Entscheid in Spec 002).

## 10. Risiken

| Risiko | Massnahme |
|---|---|
| Falsche Beträge oder Bedingungen | Parameter mit Quelle und Verifizierung, Fallbeispiele von Sandro, Fachperson vor Livegang, Feedback-Funktion |
| Haftung | Deutliche Hinweise, keine verbindlichen Formulierungen, Impressum mit Kontakt, Methodik-Seite |
| Verwechslung mit offiziellem Angebot | Eigenes Design, klare Absenderangabe, nur Links auf offizielle Seiten |
| Wegleitung 2026 erscheint spät oder ändert Details | Katalog als Entwurf führen, Abgleich als eigener Task, `published`-Status pro Steuerjahr |
| Blazor-WebAssembly-Ladezeit | Trimming, Lazy Loading, Static SSR für die Startseite, Ladeanzeige |
| Missbrauch der öffentlichen API | Rate-Limiting, Grössenbegrenzung, keine personenbezogenen Daten gespeichert |

## 11. Entscheidungsprotokoll

| Datum | Entscheidung | Grund |
|---|---|---|
| 2026-12-09 | Blazor Web App mit WebAssembly für Fragebogen und Auswertung | Antworten bleiben im Browser; starkes Datenschutzargument |
| 2026-12-09 | Regeln in C#, Beträge als Parameter im YAML-Katalog | Logik testbar und typisiert, Beträge pro Jahr ohne Codeänderung |
| 2026-12-09 | YAML im Git als Quelle der Wahrheit, Postgres als Laufzeitkopie | Fachliche Änderungen sind im Pull Request reviewbar |
| 2026-12-09 | Keine Steuerberechnung in Version 1 | Hoher Aufwand (Tarife, Gemeinden), hohes Fehler- und Haftungsrisiko |
| 2026-12-09 | Kein MAUI | Web-App reicht für die Demo, eine Codebasis |
