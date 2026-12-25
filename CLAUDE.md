# CLAUDE.md – TaxBear

## Projekt

TaxBear ist eine Web-App für natürliche Personen im Kanton Bern: angestellt, selbständig oder nicht erwerbstätig. Sie stellt einige einfache Fragen und listet danach die Steuerabzüge auf, die die Person in ihrer Steuererklärung geltend machen kann: für die Kantons- und Gemeindesteuern des Kantons Bern und für die direkte Bundessteuer, mit Maximalbeträgen, Bedingungen, benötigten Belegen, dem Ort in der Steuererklärung und der Ziffer in der Veranlagungsverfügung.

Version 1 ist eine kostenlose Demo für die Steuerjahre 2026 (Steuererklärung, die 2027 ausgefüllt wird) und 2027; das Steuerjahr 2026 hat Vorrang. Spec 002 hat das Design erneuert und einen Umschalter für hell und dunkel, einen Demo-Modus für den Server und einen Fragebogen gebracht, der Frage für Frage führt. Eine spätere Spec erweitert TaxBear für Unternehmen (juristische Personen) als kostenpflichtiges Premium-Angebot. Die Architektur soll das ermöglichen, Spec 001 und Spec 002 bauen es aber nicht.

## Arbeitsweise: Spec-driven Development

Die Quelle der Wahrheit liegt in den Specs unter `specs/`, je Spec ein Ordner mit:

- `spec.md`: das Was und Warum, also Anforderungen, Akzeptanzkriterien und Nicht-Ziele.
- `plan.md`: das Wie, also Architektur, Regelmodell, Datenmodell, Datenschutz, Betrieb und Entscheidungsprotokoll.
- `tasks.md`: die Umsetzungsschritte mit Checkboxen.

Die Specs:

- `specs/001-taxbear-np-bern/`: Version 1 für natürliche Personen im Kanton Bern. Dazu kommt `abzuege.md`. Es hält je Abzug fest, was die Quellen sagen: Ort in der Steuererklärung, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Bezug, Steuerart, Parameter ohne Werte und Änderungen 2027. Es ist die Arbeitsgrundlage für den Katalog. Spec 001 ruhte ab 2026-12-17, bis die Wegleitung 2026 am 2026-12-21 als PDF erschien; Task 7.1 hat den Katalog 2026 damit abgeglichen. Seit 2026-12-23 ist der Katalog 2026 verifiziert (Task 7.1d).
- `specs/002-redesign-demo/`: Redesign, Umschalter für hell und dunkel, Demo-Modus auf dem Server und Fragebogen Schritt für Schritt (US-4, ab Version 0.2). Sie ist seit 2026-12-22 umgesetzt. Sie ändert Darstellung und Betrieb, nicht den Inhalt. Spec 001 gilt weiter, ausser wo Spec 002 eine Abweichung nennt.

Aktiv ist Spec 001. Als Nächstes korrigiert Task 001/7.4b die zwei Befunde aus der Prüfung des Katalogs 2027 durch einen KI-Agenten (Task 001/7.4a), dann folgt nach einer Prüfung der neuen und geänderten Werte durch eine Person Task 001/7.4; Task 001/6.4b braucht Testpersonen, Task 001/7.5 die Wegleitung 2027. Vor der Veröffentlichung des Katalogs 2026 (Task 001/7.1b) steht der Abgleich mit TaxMe-Online 2026 an, sobald die Steuerverwaltung es verlinkt (Task 001/7.6c).

«Task 1.1» meint einen Task der eigenen Spec, «Task 001/7.1» einen Task einer anderen Spec.

Regeln:

1. Vor jeder Aufgabe `spec.md`, `plan.md` und den betroffenen Task in `tasks.md` der Spec lesen, zu der der Task gehört. Bei Spec 002 auch die Teile von Spec 001, die der Task berührt, und bei Arbeiten am Katalog auch `abzuege.md`.
2. Immer nur einen Task bearbeiten. Danach die Checkbox abhaken und in zwei, drei Sätzen zusammenfassen, was gemacht wurde.
3. Wenn eine Anforderung unklar ist oder der Plan nicht aufgeht: anhalten und nachfragen. Nie stillschweigend vom Plan abweichen. Eine Abweichung wird zuerst im Entscheidungsprotokoll der `plan.md` ihrer Spec festgehalten und erst danach umgesetzt.
4. Nichts bauen, was nicht in einer `spec.md` steht. Ideen für später kommen in die `spec.md` der passenden Spec unter «Offene Fragen».
5. Zu jedem Task gehören Tests, die seine Akzeptanzkriterien prüfen.

## Fachliche Korrektheit (wichtigste Regel)

TaxBear macht Aussagen über Steuerrecht. Falsche Beträge oder Bedingungen schaden den Nutzerinnen und dem Ruf des Projekts. Deshalb gilt immer:

- Keine Beträge, Prozentsätze, Grenzen oder Bedingungen aus dem Gedächtnis. Jeder Wert kommt aus einer offiziellen Quelle (Steuerverwaltung des Kantons Bern, ESTV) und wird in den Parameterdateien mit der ID der Quelle im Register und der Fundstelle (Seite oder Ziffer) festgehalten; Abrufdatum und Prüfsumme der Quelle stehen im Register.
- Quelldateien werden beim Abruf mit SHA-256 erfasst, in `catalog/<jahr>/sources.yaml` registriert und ausserhalb des öffentlichen Repos archiviert (plan.md, Abschnitt 3; README, «Quellen»).
- Ein Katalog nutzt nur Quellen, die für sein Steuerjahr gelten. Werte des Vorjahrs sind nie Platzhalter: Fehlt eine Quelle, bleibt der Wert leer und der Abzug in diesem Jahr ausgeblendet. Einzige Ausnahme ist der Ort in der Steuererklärung, solange die Wegleitung des Jahres fehlt; dann steht dabei «gemäss Wegleitung <Vorjahr>». Ebenso der Pfad in TaxMe-Online, solange TaxMe-Online des Steuerjahrs fehlt; dann steht dabei «gemäss TaxMe-Online <Vorjahr>».
- Ist eine Quelle unklar, widersprüchlich oder nicht auffindbar: anhalten und Sandro fragen. Nie eine plausible Annahme treffen.
- Jeder Parameter und jeder Abzug hat einen Verifizierungsvermerk (`verified`). Claude darf Werte und Angaben erfassen, aber nie als verifiziert markieren. Das macht Sandro nach eigener Prüfung. Ändern sich Wert, Quelle oder Fundstelle, verfällt die Verifizierung.
- Die App zeigt nur Abzüge an, deren Angaben und Parameter alle verifiziert sind. Unverifizierte Abzüge sind nur im Demo-Modus sichtbar (`TAXBEAR_SHOW_UNVERIFIED=true`, lokal und auf dem Server) und deutlich markiert: Hinweis «Demo» auf jeder Seite und «Nicht geprüft» auf jeder Karte (Task 002/1.1).
- Änderungen an Regeln oder Parametern brauchen immer Tests mit Fallbeispielen und werden im Pull Request mit dem Label `fachlich` gekennzeichnet. Das Label gilt auch für Änderungen an der Auswahl der Quellen.
- Texte für Nutzer sind verständlich, aber nie verbindlicher als die Quelle. Formulierungen wie «kannst du geltend machen, wenn …» statt «steht dir zu».

## Befehle

Docker ist die Referenzumgebung. Was dort nicht läuft, gilt als nicht fertig.

```bash
cp .env.example .env                                  # einmalig, Werte eintragen
docker compose up -d --build                          # db + web
docker compose ps                                     # Status inkl. Healthchecks
docker compose logs -f web
docker compose run --rm --no-deps web catalog validate   # Katalog, Quellen und Verifizierungen prüfen
docker compose run --rm --no-deps web catalog fingerprint <jahr> <be|ch|deduction> <id>   # Fingerprint für Sandros Verifizierung
docker compose run --rm web feedback list             # Feedback auslesen
docker compose run --rm web feedback done <id>        # Meldungen als erledigt markieren
docker compose run --rm web stats list                # Nutzungszahlen der letzten 30 Tage
docker compose down                                   # stoppen (Daten bleiben im Volume)
```

Die App läuft unter `http://127.0.0.1:8080` (Port über `WEB_HOST_PORT` in `.env`; auf Sandros Rechner 8081, weil 8080 belegt ist).

Lokale Entwicklung:

```bash
dotnet restore
dotnet build -warnaserror
dotnet test                                           # Unit-, Regel-, Komponenten- und Datenbanktests (braucht Docker)
dotnet format --verify-no-changes
docker compose up -d db                               # lokal auf 127.0.0.1:5433 (DB_HOST_PORT)
dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5433;Database=taxbear;Username=taxbear;Password=..." --project src/TaxBear.Web   # einmalig
dotnet run --project src/TaxBear.Web
dotnet run --project src/TaxBear.Web -- catalog validate   # Katalog im Repo prüfen, ohne Docker und ohne DB
dotnet tool restore                                   # dotnet-ef
dotnet ef migrations add <Name> --project src/TaxBear.Data   # nach Modelländerungen; angewendet beim Start von web
dotnet test tests/TaxBear.E2E                         # Playwright gegen den laufenden Stack
```

## Datenschutz

- Antworten aus dem Fragebogen und eingegebene Beträge verlassen den Browser nicht. Fragebogen und Auswertung laufen als WebAssembly im Browser. Der Server erhält keine Antworten, auch nicht in Logs.
- Während der Sitzung liegen die Antworten im sessionStorage des Tabs und verschwinden beim Schliessen. Dauerhaft im localStorage nur auf ausdrücklichen Wunsch und mit Löschknopf.
- Die Wahl der Darstellung («Hell» oder «Dunkel») speichert der Browser im localStorage unter `taxbear.darstellung`, ohne Bezug zu Antworten und ohne Cookie; «System» entfernt den Eintrag, «Daten löschen» lässt ihn stehen (Spec 002, AK-2.3).
- Keine Antworten in URLs und keine Requests, die von Antworten abhängen (kein Lazy Loading nach Antworten; die Kataloge aller angebotenen Steuerjahre immer vollständig laden, unabhängig von der Jahreswahl). Keine Interactive-Server-Komponenten.
- Keine Tracking-Cookies, keine Analyse- oder Werbedienste von Dritten, keine externen Fonts oder Skripte. Nutzungsstatistik nur als anonyme Zähler ohne Bezug zu Antworten (plan.md, Abschnitt 6).
- Feedback-Formular speichert nur Text, Art, betroffene Regel, Steuerjahr und Zeitpunkt, keine Antworten und keine IP-Adressen. Ausgelesen wird es nur per CLI.
- Backups der DB enthalten die Meldungen; jedes verschwindet spätestens 14 Tage nach seiner Entstehung, wie es die Datenschutzerklärung sagt (Task 6.2). Deshalb kein Backup und keine Snapshots beim Hoster (Task 6.3).
- Der Server steht bei netcup in Nürnberg, Deutschland (Task 6.3). Die Datenschutzerklärung nennt Hoster und Staat (Art. 19 Abs. 4 DSG); ändert sich der Hoster oder der Standort, ändert sie mit.

## Docker

- Services in `docker-compose.yml`:
  - `db`: Image `postgres:19-trixie` (Version fixieren), Healthcheck mit `pg_isready`, Volume `pgdata` auf `/var/lib/postgresql`. Lokal veröffentlicht auf `127.0.0.1:${DB_HOST_PORT}` (Standard 5433). Die DB enthält nur Feedback und Tageszähler, nicht den Katalog.
  - `web`: ASP.NET Core mit Blazor (Server-Teil und WebAssembly-Client in einem Image). Startet erst, wenn `db` healthy ist. Führt beim Start die Migrationen aus und lädt und validiert den Katalog aus den Dateien im Image. Setzt Security-Header (inkl. Content-Security-Policy) und Rate-Limiting selbst. Healthcheck auf `GET /health` über den CLI-Befehl `healthcheck` der App (kein curl im Image).
- `docker-compose.prod.yml` (Task 6.1): ergänzt `docker-compose.yml`, auf dem Server über `COMPOSE_FILE` in `.env` (README, «Produktion»). Dazu kommt `caddy`: Image `caddy:2.11.9` (Version fixieren), Konfiguration in `caddy/Caddyfile`, TLS für `TAXBEAR_DOMAIN`, kein Access-Log, ein Filter löscht Adresse, Port und Header des Clients aus den übrigen Meldungen, keine Header `Server` und `Via` (plan.md, Abschnitt 6). Dazu kommt `backup` (Task 6.2): dasselbe Image wie `db`, Skript `db/backup.sh`, Backup mit `pg_dump` beim Start und täglich um 03:00 Schweizer Zeit in den Ordner `BACKUP_DIR` (kein Volume), Rechte 600 für `postgres`, spätestens nach 14 Tagen gelöscht, Healthcheck auf ein Backup der letzten 26 Stunden; Wiederherstellung mit `restore` (README, «Backup und Wiederherstellung»). `db`, `web` und `backup` ohne Ports nach aussen und ohne Internet (Netze `public` nur für Caddy, `proxy` für Caddy und web, `backend` für web, db und backup); `TAXBEAR_TRUSTED_PROXY` (Adresse von Caddy) fest, `TAXBEAR_SHOW_UNVERIFIED` aus `.env` wie lokal (Demo, Task 002/1.1); `restart: unless-stopped` und Logs je Dienst höchstens 3 × 10 MB.
- Server (Task 6.3): VPS von netcup («VPS Lite 1 G12.5s», 4 GB RAM), Ubuntu 26.04 LTS, SSH nur mit Schlüssel, automatische Sicherheitsupdates, `ufw` ohne Log, Docker aus dem Repository von Docker. Ein Klon des Repos unter `/opt/taxbear`; der Server baut die App selbst, ohne Registry. Einrichten und Updates nach README, «Server einrichten». Befehle auf dem Server nur mit Sandros Freigabe.
- Dockerfile: Multi-Stage-Build (`mcr.microsoft.com/dotnet/sdk:10.0` zum Bauen, `aspnet:10.0` zur Laufzeit), Ausführung als Non-Root-User.
- Konfiguration nur über `.env` (`env_file`). Keine Secrets im Image und keine in `docker-compose.yml`.
- `.dockerignore`: `.git`, `bin/`, `obj/`, `node_modules/`, `.env`, `TestResults/`.
- Neue Abhängigkeit, neue Konfiguration oder neuer Service: Dockerfile, Compose-Dateien und `.env.example` im selben Task anpassen.
- Ports lokal nur auf `127.0.0.1` binden.

## Git

- `main` ist jederzeit lauffähig und auf GitHub geschützt. Nie direkt auf `main` committen, nie force-push auf `main`.
- Vor jedem Task: `git checkout main && git pull`, dann einen Branch `task/<spec>-<nr>-<kurzname>` anlegen, z. B. `task/002-1.1-demo`. Ältere Branches von Spec 001 tragen keine Spec, z. B. `task/2.3-fahrkosten`.
- Kleine, in sich geschlossene Commits nach Conventional Commits (`feat:`, `fix:`, `test:`, `rules:`, `docs:`, `refactor:`, `chore:`, `ci:`). Commit-Messages auf Englisch. `rules:` für Änderungen an Regeln oder Parametern.
- Vor jedem Commit `git status` und `git diff --staged` prüfen. Nie committen: `.env`, Secrets, `bin/`, `obj/`, Datenbank-Dumps.
- Ist der Task fertig (Definition of Done): Branch pushen und mit `gh pr create` einen Pull Request eröffnen. Titel: Task-Nummer mit Spec und Name, z. B. «002/1.1 Demo-Modus». Beschreibung: was umgesetzt wurde, wie es getestet wurde, betroffene Regeln und Quellen, Abweichungen vom Plan. Bei Änderungen an Regeln, Parametern oder Quellen das Label `fachlich` setzen.
- Gemergt wird erst nach grüner CI, und zwar von Sandro, nicht von Claude.
- Ist `gh` nicht verfügbar oder schlägt der Push fehl: anhalten und melden, nicht improvisieren.

## Projektstruktur

```
src/
  TaxBear.Domain/        Antwortmodell, Bedingungslogik, Katalog-Verträge, Regeln, Ergebnisse (keine Abhängigkeiten, trimming-sicher, läuft auch im Browser)
  TaxBear.Catalog/       Laden und Validieren der YAML-Dateien (nur Server und CLI), Katalog-Export als JSON
  TaxBear.Data/          EF Core, Postgres, Migrationen (Feedback, Tageszähler)
  TaxBear.Web/           ASP.NET Core Host: Katalog-API, Feedback- und Statistik-API, Seiten, Security-Header, Health, CLI-Befehle
  TaxBear.Web.Client/    Blazor-WebAssembly: Fragebogen, Auswertung, Export (referenziert nur TaxBear.Domain)
catalog/
  schemas/               JSON-Schemas der Katalogdateien (Draft 7), in TaxBear.Catalog eingebettet
  2026/
    catalog.yaml         Status (draft/published), taxpayer_kind, Steuerhoheiten mit Steuerarten
    parameters.be.yaml   Parameter Kanton Bern mit Quellen
    parameters.ch.yaml   Parameter direkte Bundessteuer mit Quellen
    questions.yaml       Fragen, Optionen, Bedingungen, Texte (de; fr vorbereitet)
    deductions.yaml      Angaben der Abzüge: Titel, Ort in der Steuererklärung und in TaxMe-Online, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Erklärtexte, Verifizierung
    sources.yaml         Quellenregister: Fassung, URL, Abrufdatum, SHA-256, Archivdatei, Web-Archiv-Link
  2027/                  gleich aufgebaut wie 2026
tests/
  TaxBear.Domain.Tests/  Regeltests und Fallbeispiele
  TaxBear.Catalog.Tests/
  TaxBear.Web.Tests/     bUnit-Komponententests, API-Tests
  TaxBear.E2E/           Playwright (nicht in der Solution, läuft separat gegen den Stack)
  Shared/                gemeinsame Hilfen für die Tests, als Datei in die Testprojekte verlinkt
  cases/<jahr>/          Fallbeispiele (Personas) mit erwarteten Abzügen, je Steuerjahr
specs/001-taxbear-np-bern/
specs/002-redesign-demo/
TaxBear.slnx
global.json
Directory.Build.props
Directory.Packages.props
Dockerfile
docker-compose.yml
docker-compose.prod.yml  Produktion: Caddy mit TLS und Backup der DB, ergänzt docker-compose.yml
caddy/Caddyfile          Konfiguration von Caddy
db/backup.sh             Backup und Wiederherstellung der DB in Produktion (Dienst backup)
dotnet-tools.json        lokale Werkzeuge (dotnet-ef)
.github/workflows/ci.yml
.github/dependabot.yml
```

## Code-Konventionen

- .NET 10, C# mit `Nullable` aktiviert und `TreatWarningsAsErrors`. Paketversionen zentral in `Directory.Packages.props`.
- `TaxBear.Domain` bleibt frei von Infrastruktur (kein EF, kein HTTP, keine UI), damit Regeln im Browser und in Tests gleich laufen.
- Regel-Logik in C#, Beträge und Grenzen als Parameter pro Steuerjahr und Steuerhoheit. Keine Zahl aus dem Steuerrecht im C#-Code und keine in Fragebedingungen (dort nur Parameterreferenzen). Texte der Abzüge nennen Werte nur als Platzhalter `{be:schluessel}` bzw. `{ch:schluessel}` (plan.md, Abschnitt 3, Parameter).
- Keine Reflection in `TaxBear.Domain` und `TaxBear.Web.Client`, damit Trimming im Release-Build nichts bricht. JSON über System.Text.Json mit Source-Generator.
- Geldbeträge als `decimal` in CHF. Rundung nur bei der Anzeige. Anzeige in fester eigener Schreibweise, nicht abhängig von der Kultur.
- Texte für Nutzer in Ressourcen bzw. im Katalog, nie im Code verstreut. Deutsch zuerst, Französisch vorbereitet.
- Barrierefreiheit: semantisches HTML, Tastaturbedienung, Kontraste nach WCAG 2.1 AA, mobile zuerst.
- Gestaltung: Farben, Schrift, Abstände, Formen, Schatten und Bewegung nur über die Variablen in `app.css`, gleich wie im freigegebenen Entwurf von Spec 002; jede Farbe hell und dunkel mit `light-dark()` (`PaletteTests`).
- Logging über `ILogger`, ohne Nutzereingaben.

## CI (GitHub Actions)

`.github/workflows/ci.yml` läuft bei jedem Pull Request auf `main`, bei jedem Push auf `main` und auf Wunsch manuell. Die Jobs «Build und Tests» und «Docker-Stack» sind Pflicht für `main`; ihre Namen nur zusammen mit dem Branch-Schutz ändern.

1. «Build und Tests»: `dotnet build -warnaserror`, `dotnet format --verify-no-changes` (Solution und `tests/TaxBear.E2E`), `catalog validate` (Schema, Referenzen, Quellen mit Prüfsumme, gültige Verifizierungen), `dotnet test` (ohne E2E, mit Fallbeispielen und Abdeckungsprüfung; die Datenbanktests laufen über Testcontainers).
2. «Docker-Stack»: `.env` aus `.env.example` mit zufälligem Passwort, `docker compose build`, `catalog validate` gegen das gebaute Image, Stack starten, warten bis `db` und `web` healthy sind, E2E-Tests mit Playwright (Referenzfall und Personas 1 bis 4 von Anfang bis Auswertung, Datenschutztest mit eindeutigen Testwerten, Wahl des Steuerjahrs, Feedback-Formular, Sicherheit, Barrierefreiheit mit axe auf 390, 768 und 1280 px, hell und dunkel, mit der Prüfung auf waagrechtes Scrollen auch bei 400 % Zoom und einem Rundgang mit Tab in jedem Zustand, Darstellung, Umschalter für hell und dunkel, Layout der Seiten, Hilfe als Symbol mit Blase, Karten und Übersicht der Auswertung, Auswertung vor dem Ende des Fragebogens, Zustand, Tastatur, Checkliste am Bildschirm und im Druck, Demo-Modus; den Bericht der axe-Prüfung übernimmt die Zusammenfassung des Laufs, die Bildschirmfotos aller Seiten und Zustände das Artefakt `bilder`), «Feedback per CLI» (eine Meldung per curl speichern, mit `feedback list` lesen und mit `feedback done` als erledigt markieren), «Statistik per CLI» (je eine Nachricht `started` und `completed` per curl schicken und mit `stats list --all` prüfen, dass beide Totale um 1 steigen), danach `docker compose down -v`. Die Ladezeitmessung ist nur ein Bericht in der Zusammenfassung des Laufs und bricht die CI nicht ab. Zum Schluss der Produktions-Stack mit Caddy (`COMPOSE_FILE` in `.env`, `taxbear.localhost`, internes Zertifikat von Caddy): «Produktions-Stack prüfen» (HTTPS mit HSTS und CSP ohne `Server` und `Via`, Umleitung von HTTP, Demo mit `TAXBEAR_SHOW_UNVERIFIED=true` aus `.env` (Hinweis, `X-Robots-Tag`, Entwurf 2026, kein Steuerjahr ohne Fragekarten), ein gefälschtes `X-Forwarded-For` umgeht das Rate-Limiting nicht, kein Internet für `web`, `db` und `backup`, nach einem 502 und einem Fehler im TLS-Handshake keine Client-Daten in den Logs) und «Backup und Wiederherstellung prüfen» mit den Befehlen aus dem README (Backup beim Start und von Hand, Rechte, Zeitzone, Aufbewahrung, Healthcheck, `restore` bricht ab, solange web läuft, ein beschädigtes Backup und ein Fehler beim Einspielen ändern die DB nicht, Wiederherstellung über eine geänderte DB und nach `docker compose down -v`), danach wieder `docker compose down -v`.

Actions werden per Commit-SHA fixiert (im Repo Pflicht, nur Actions von GitHub erlaubt). Dependabot schlägt einmal im Monat Updates dafür vor.

## Leitplanken

- TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus. Das steht gut sichtbar auf der Startseite, in der Auswertung und im Export.
- TaxBear gibt sich nie als offizielles Angebot aus: keine Logos, Farben oder Formulierungen, die an die Steuerverwaltung des Kantons Bern oder TaxMe erinnern. Offizielle Quellen werden verlinkt, nicht nachgeahmt.
- Neutral und vollständig: Abzüge werden nach fachlichen Kriterien gezeigt, nicht nach Produkten. Keine Werbung für Banken, Versicherungen oder 3a-Anbieter in Version 1.
- Nur öffentliche Quellen. Kein Code und kein internes Wissen aus beruflichen Projekten.

## Definition of Done

- Build ohne Warnungen, `dotnet format` sauber, Tests grün.
- Akzeptanzkriterien des Tasks erfüllt.
- `docker compose up -d --build` startet ohne Fehler, `db` und `web` sind healthy, die betroffene Funktion ist im Browser unter `127.0.0.1:8080` (bzw. `WEB_HOST_PORT`) nutzbar.
- Bei Regel- oder Parameteränderungen: `catalog validate` grün, Fallbeispiele ergänzt, Quellen angegeben und archiviert, Label `fachlich` gesetzt.
- Bei UI-Änderungen: auf Smartphone (390 px), Tablet (768 px) und Desktop (1280 px) geprüft, je hell und dunkel; Tastaturbedienung funktioniert.
- `README.md` und `.env.example` sind aktuell.
- `tasks.md` abgehakt, Abweichungen im Entscheidungsprotokoll.
- Branch gepusht, Pull Request eröffnet, CI grün.
