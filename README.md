# TaxBear

TaxBear ist eine Web-App für natürliche Personen im Kanton Bern: angestellt, selbständig oder nicht erwerbstätig. Sie stellt einige einfache Fragen und listet danach die Steuerabzüge auf, die man in der Steuererklärung geltend machen kann, für die Kantons- und Gemeindesteuern und für die direkte Bundessteuer.

> **Hinweis:** TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus. TaxBear ist kein Angebot der Steuerverwaltung des Kantons Bern oder der Eidgenössischen Steuerverwaltung. Ob ein Abzug gewährt wird, entscheidet die Steuerverwaltung bei der Veranlagung.

## Stand

In Entwicklung. Version 1 wird eine kostenlose Demo für das Steuerjahr 2026. Noch sind keine Abzüge erfasst und geprüft.

## Starten mit Docker

Voraussetzungen: Docker mit Docker Compose.

```bash
cp .env.example .env          # einmalig: POSTGRES_PASSWORD setzen und dasselbe Passwort in ConnectionStrings__Default
docker compose up -d --build  # db und web
docker compose ps             # beide «healthy»
docker compose down           # stoppen, die Daten bleiben im Volume
```

Die App läuft unter http://127.0.0.1:8080, `GET /health` meldet den Zustand. Ist Port 8080 belegt, in `.env` einen anderen `WEB_HOST_PORT` setzen. Die Datenbank ist lokal unter `127.0.0.1:5433` erreichbar (`DB_HOST_PORT`).

## Entwicklung

Voraussetzungen: .NET SDK 10.0.400 oder neuer (siehe `global.json`), Git, Docker mit Docker Compose.

```bash
dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet format tests/TaxBear.E2E/TaxBear.E2E.csproj --verify-no-changes
dotnet test                       # Unit-, Komponenten- und API-Tests
dotnet run --project src/TaxBear.Web
```

### E2E-Tests

Die E2E-Tests (Playwright) laufen gegen den gestarteten Docker-Stack und liegen nicht in der Solution:

```bash
docker compose up -d --build
dotnet test tests/TaxBear.E2E
```

Beim ersten Lauf lädt Playwright die Headless-Shell von Chromium ins Benutzerprofil (unter Windows `%LOCALAPPDATA%\ms-playwright`, rund 300 MB). Die Adresse des Stacks kommt aus `WEB_HOST_PORT` in `.env`; `TAXBEAR_BASE_URL` überschreibt sie. Die Ladezeitmessung (gedrosselt auf 10 Mbit/s, 100 ms Latenz und vierfach langsamere CPU) schreibt ihren Bericht nach `TestResults/e2e/ladezeit.md`.

## Arbeitsweise

TaxBear entsteht nach Spec-driven Development. Die Quelle der Wahrheit liegt in `specs/001-taxbear-np-bern/`: `spec.md` (Was und Warum), `plan.md` (Wie), `tasks.md` (Umsetzungsschritte). Die Arbeitsregeln für Claude Code stehen in `CLAUDE.md`.

## Lizenz

MIT, siehe `LICENSE`.
