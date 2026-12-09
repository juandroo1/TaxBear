# CLAUDE.md – TaxBear

## Projekt

TaxBear ist eine Web-App für Privatpersonen im Kanton Bern. Sie stellt einige einfache Fragen und listet danach die Steuerabzüge auf, die die Person in ihrer Steuererklärung geltend machen kann: für die Kantons- und Gemeindesteuern des Kantons Bern und für die direkte Bundessteuer, mit Maximalbeträgen, Bedingungen, benötigten Belegen und der Ziffer in der Steuererklärung.

Version 1 ist eine kostenlose Demo für das Steuerjahr 2026 (Steuererklärung, die 2027 ausgefüllt wird). Eine spätere Spec (002) erweitert TaxBear für Unternehmen als kostenpflichtiges Premium-Angebot. Die Architektur soll das ermöglichen, Spec 001 baut es aber nicht.

## Arbeitsweise: Spec-driven Development

Die Quelle der Wahrheit liegt in `specs/001-taxbear-np-bern/`:

- `spec.md` beschreibt das Was und Warum: Anforderungen, Akzeptanzkriterien, Nicht-Ziele.
- `plan.md` beschreibt das Wie: Architektur, Regelmodell, Datenmodell, Datenschutz, Betrieb, Entscheidungsprotokoll.
- `tasks.md` enthält die Umsetzungsschritte mit Checkboxen.

Regeln:

1. Vor jeder Aufgabe `spec.md`, `plan.md` und den betroffenen Task in `tasks.md` lesen.
2. Immer nur einen Task bearbeiten. Danach die Checkbox abhaken und in zwei, drei Sätzen zusammenfassen, was gemacht wurde.
3. Wenn eine Anforderung unklar ist oder der Plan nicht aufgeht: anhalten und nachfragen. Nie stillschweigend vom Plan abweichen. Eine Abweichung wird zuerst im Entscheidungsprotokoll von `plan.md` festgehalten und erst danach umgesetzt.
4. Nichts bauen, was nicht in `spec.md` steht. Ideen für später kommen in `spec.md` unter «Offene Fragen».
5. Zu jedem Task gehören Tests, die seine Akzeptanzkriterien prüfen.

## Fachliche Korrektheit (wichtigste Regel)

TaxBear macht Aussagen über Steuerrecht. Falsche Beträge oder Bedingungen schaden den Nutzerinnen und dem Ruf des Projekts. Deshalb gilt immer:

- Keine Beträge, Prozentsätze, Grenzen oder Bedingungen aus dem Gedächtnis. Jeder Wert kommt aus einer offiziellen Quelle (Steuerverwaltung des Kantons Bern, ESTV) und wird in den Parameterdateien mit Quelle, Fundstelle (Seite oder Ziffer) und Abrufdatum festgehalten.
- Ist eine Quelle unklar, widersprüchlich oder nicht auffindbar: anhalten und Sandro fragen. Nie eine plausible Annahme treffen.
- Jeder Parameter hat ein Feld `verified_by`. Claude darf Werte erfassen, aber nie als verifiziert markieren. Das macht Sandro nach eigener Prüfung.
- Die App zeigt nur Regeln an, deren Parameter alle verifiziert sind. Unverifizierte Regeln sind nur im Entwicklungsmodus sichtbar und deutlich markiert.
- Änderungen an Regeln oder Parametern brauchen immer Tests mit Fallbeispielen und werden im Pull Request mit dem Label `fachlich` gekennzeichnet.
- Texte für Nutzer sind verständlich, aber nie verbindlicher als die Quelle. Formulierungen wie «kannst du geltend machen, wenn …» statt «steht dir zu».

## Befehle

Docker ist die Referenzumgebung. Was dort nicht läuft, gilt als nicht fertig.

```bash
cp .env.example .env                                  # einmalig, Werte eintragen
docker compose up -d --build                          # db + web
docker compose ps                                     # Status inkl. Healthchecks
docker compose logs -f web
docker compose run --rm web catalog validate          # Regelkatalog und Parameter prüfen
docker compose run --rm web catalog import            # Katalog aus den Dateien in die DB laden
docker compose down                                   # stoppen (Daten bleiben im Volume)
```

Die App läuft unter `http://127.0.0.1:8080`.

Lokale Entwicklung:

```bash
dotnet restore
dotnet build -warnaserror
dotnet test                                           # Unit-, Regel- und Komponententests
dotnet format --verify-no-changes
docker compose up -d db
dotnet run --project src/TaxBear.Web
dotnet test tests/TaxBear.E2E                         # Playwright gegen den laufenden Stack
```

## Datenschutz

- Antworten aus dem Fragebogen und eingegebene Beträge verlassen den Browser nicht. Fragebogen und Auswertung laufen als WebAssembly im Browser. Der Server erhält keine Antworten, auch nicht in Logs.
- Speichern des Fortschritts nur auf ausdrücklichen Wunsch im Browser (localStorage) und mit Löschknopf.
- Keine Tracking-Cookies, keine Analyse- oder Werbedienste von Dritten, keine externen Fonts oder Skripte. Nutzungsstatistik nur als anonyme Zähler ohne Bezug zu Antworten (plan.md, Abschnitt 6).
- Feedback-Formular speichert nur den Text und die betroffene Regel, keine Antworten und keine IP-Adressen.

## Docker

- Services in `docker-compose.yml`:
  - `db`: Image `postgres:17` (Version fixieren), Healthcheck mit `pg_isready`, Volume `pgdata`.
  - `web`: ASP.NET Core mit Blazor (Server-Teil und WebAssembly-Client in einem Image). Startet erst, wenn `db` healthy ist. Führt beim Start Migrationen und den Katalog-Import aus. Healthcheck auf `GET /health`.
- `docker-compose.prod.yml` (ab Phase 6): Reverse Proxy mit TLS (Caddy), Security-Header, Rate-Limiting, Backups der DB.
- Dockerfile: Multi-Stage-Build (`mcr.microsoft.com/dotnet/sdk:10.0` zum Bauen, `aspnet:10.0` zur Laufzeit), Ausführung als Non-Root-User.
- Konfiguration nur über `.env` (`env_file`). Keine Secrets im Image und keine in `docker-compose.yml`.
- `.dockerignore`: `.git`, `bin/`, `obj/`, `node_modules/`, `.env`, `TestResults/`.
- Neue Abhängigkeit, neue Konfiguration oder neuer Service: Dockerfile, Compose-Dateien und `.env.example` im selben Task anpassen.
- Ports lokal nur auf `127.0.0.1` binden.

## Git

- `main` ist jederzeit lauffähig. Nie direkt auf `main` committen, nie force-push auf `main`.
- Vor jedem Task: `git checkout main && git pull`, dann einen Branch `task/<nr>-<kurzname>` anlegen, z. B. `task/2.3-fahrkosten`.
- Kleine, in sich geschlossene Commits nach Conventional Commits (`feat:`, `fix:`, `test:`, `rules:`, `docs:`, `refactor:`, `chore:`, `ci:`). Commit-Messages auf Englisch. `rules:` für Änderungen an Regeln oder Parametern.
- Vor jedem Commit `git status` und `git diff --staged` prüfen. Nie committen: `.env`, Secrets, `bin/`, `obj/`, Datenbank-Dumps.
- Ist der Task fertig (Definition of Done): Branch pushen und mit `gh pr create` einen Pull Request eröffnen. Titel: Task-Nummer und Name. Beschreibung: was umgesetzt wurde, wie es getestet wurde, betroffene Regeln und Quellen, Abweichungen vom Plan. Bei Regeländerungen das Label `fachlich` setzen.
- Gemergt wird erst nach grüner CI, und zwar von Sandro, nicht von Claude.
- Ist `gh` nicht verfügbar oder schlägt der Push fehl: anhalten und melden, nicht improvisieren.

## Projektstruktur

```
src/
  TaxBear.Domain/        Antwortmodell, Regel-Interface, Regeln, Ergebnisse (keine Abhängigkeiten, läuft auch im Browser)
  TaxBear.Catalog/       Laden und Validieren von Fragen und Parametern, Katalog-Export als JSON
  TaxBear.Data/          EF Core, Postgres, Migrationen, Repositories
  TaxBear.Web/           ASP.NET Core Host: API, Seiten, Health, Katalog-Import, CLI-Befehle
  TaxBear.Web.Client/    Blazor-WebAssembly: Fragebogen, Auswertung, Export
catalog/
  2026/
    parameters.be.yaml   Parameter Kanton Bern mit Quellen
    parameters.ch.yaml   Parameter direkte Bundessteuer mit Quellen
    questions.yaml       Fragen, Optionen, Bedingungen, Texte (de; fr vorbereitet)
    deductions.yaml      Metadaten der Abzüge: Titel, Ziffer, Belege, Erklärtexte
tests/
  TaxBear.Domain.Tests/  Regeltests und Fallbeispiele
  TaxBear.Catalog.Tests/
  TaxBear.Web.Tests/     bUnit-Komponententests, API-Tests
  TaxBear.E2E/           Playwright
  cases/2026/            Fallbeispiele (Personas) mit erwarteten Abzügen
specs/001-taxbear-np-bern/
Directory.Build.props
Directory.Packages.props
Dockerfile
docker-compose.yml
.github/workflows/ci.yml
```

## Code-Konventionen

- .NET 10, C# mit `Nullable` aktiviert und `TreatWarningsAsErrors`. Paketversionen zentral in `Directory.Packages.props`.
- `TaxBear.Domain` bleibt frei von Infrastruktur (kein EF, kein HTTP, keine UI), damit Regeln im Browser und in Tests gleich laufen.
- Regel-Logik in C#, Beträge und Grenzen als Parameter pro Steuerjahr und Steuerhoheit. Keine Zahl aus dem Steuerrecht im C#-Code.
- Geldbeträge als `decimal` in CHF. Rundung nur bei der Anzeige.
- Texte für Nutzer in Ressourcen bzw. im Katalog, nie im Code verstreut. Deutsch zuerst, Französisch vorbereitet.
- Barrierefreiheit: semantisches HTML, Tastaturbedienung, Kontraste nach WCAG 2.1 AA, mobile zuerst.
- Logging über `ILogger`, ohne Nutzereingaben.

## CI (GitHub Actions)

Bei jedem Push und Pull Request:

1. `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test` (ohne E2E).
2. `catalog validate`: Schema, Quellen vorhanden, keine Regel ohne Parameter, Fallbeispiele grün.
3. `docker compose build`, Stack starten, warten bis `web` healthy ist, Playwright-Smoke-Test (Fragebogen von Anfang bis Auswertung mit einer Persona), danach `docker compose down -v`.

## Leitplanken

- TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus. Das steht gut sichtbar auf der Startseite, in der Auswertung und im Export.
- TaxBear gibt sich nie als offizielles Angebot aus: keine Logos, Farben oder Formulierungen, die an die Steuerverwaltung des Kantons Bern oder TaxMe erinnern. Offizielle Quellen werden verlinkt, nicht nachgeahmt.
- Neutral und vollständig: Abzüge werden nach fachlichen Kriterien gezeigt, nicht nach Produkten. Keine Werbung für Banken, Versicherungen oder 3a-Anbieter in Version 1.
- Nur öffentliche Quellen. Kein Code und kein internes Wissen aus beruflichen Projekten.

## Definition of Done

- Build ohne Warnungen, `dotnet format` sauber, Tests grün.
- Akzeptanzkriterien des Tasks erfüllt.
- `docker compose up -d --build` startet ohne Fehler, `db` und `web` sind healthy, die betroffene Funktion ist im Browser unter `127.0.0.1:8080` nutzbar.
- Bei Regel- oder Parameteränderungen: `catalog validate` grün, Fallbeispiele ergänzt, Quellen angegeben, Label `fachlich` gesetzt.
- Bei UI-Änderungen: auf Smartphone-Breite (390 px) und Desktop geprüft, Tastaturbedienung funktioniert.
- `README.md` und `.env.example` sind aktuell.
- `tasks.md` abgehakt, Abweichungen im Entscheidungsprotokoll.
- Branch gepusht, Pull Request eröffnet, CI grün.
