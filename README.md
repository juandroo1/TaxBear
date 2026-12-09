# TaxBear

TaxBear ist eine Web-App für natürliche Personen im Kanton Bern: angestellt, selbständig oder nicht erwerbstätig. Sie stellt einige einfache Fragen und listet danach die Steuerabzüge auf, die man in der Steuererklärung geltend machen kann, für die Kantons- und Gemeindesteuern und für die direkte Bundessteuer.

> **Hinweis:** TaxBear ist keine Steuerberatung und füllt keine Steuererklärung aus. TaxBear ist kein Angebot der Steuerverwaltung des Kantons Bern oder der Eidgenössischen Steuerverwaltung. Ob ein Abzug gewährt wird, entscheidet die Steuerverwaltung bei der Veranlagung.

## Stand

In Entwicklung. Version 1 wird eine kostenlose Demo für das Steuerjahr 2026. Noch sind keine Abzüge erfasst und geprüft.

## Entwicklung

Voraussetzungen: .NET SDK 10.0.400 oder neuer (siehe `global.json`), Git, Docker mit Docker Compose.

```bash
dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet test
```

Docker-Stack, Datenbank und Katalog folgen mit den nächsten Tasks.

## Arbeitsweise

TaxBear entsteht nach Spec-driven Development. Die Quelle der Wahrheit liegt in `specs/001-taxbear-np-bern/`: `spec.md` (Was und Warum), `plan.md` (Wie), `tasks.md` (Umsetzungsschritte). Die Arbeitsregeln für Claude Code stehen in `CLAUDE.md`.

## Lizenz

MIT, siehe `LICENSE`.
