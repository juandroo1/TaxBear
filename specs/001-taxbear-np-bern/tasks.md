# Tasks 001 – TaxBear: Privatpersonen Kanton Bern

Immer nur einen Task gleichzeitig bearbeiten. Ein Task ist erst erledigt, wenn die Definition of Done in `CLAUDE.md` erfüllt ist.

## Phase 0 – Setup

- [ ] 0.1 Repo-Grundgerüst: Solution mit den Projekten gemäss CLAUDE.md, `Directory.Build.props` (Nullable, TreatWarningsAsErrors), `Directory.Packages.props`, `.editorconfig`, `.gitignore`, `.env.example`, README-Skelett, Lizenz (Entscheid Sandro: MIT oder proprietär wegen späterem Premium-Modell). GitHub-Repo anlegen und ersten Stand auf `main` pushen (Ausnahme vom Branch-Prinzip, da `main` noch nicht existiert)
- [ ] 0.2 Blazor Web App (Static SSR + Interactive WebAssembly) mit leerer Startseite und `GET /health`; Dockerfile (Non-Root), `docker-compose.yml` mit `db` und `web`, Healthchecks, `.dockerignore`
- [ ] 0.3 EF Core mit Npgsql, erste Migration gemäss plan.md, Abschnitt 5, automatisch beim Start von `web`
- [ ] 0.4 GitHub Actions: Build, Format, Tests, Compose-Build, Start des Stacks und Healthcheck

## Phase 1 – Katalog und Quellen

- [ ] 1.1 Quellen sichten: «Abzüge 2026 auf einen Blick», Wegleitung (2025, bzw. 2026 falls verfügbar), ESTV-Unterlagen zum Steuerjahr 2026. Liste aller Abzüge aus spec.md, Abschnitt 5, mit Ziffer, Bedingungen und benötigten Belegen in plan.md, Abschnitt 4, präzisieren. Unklarheiten als Fragen an Sandro sammeln
- [ ] 1.2 Katalogformat: JSON-Schemas für `parameters`, `questions`, `deductions`; Lader und `catalog validate` (Schema, Quellen vorhanden, Referenzen gültig)
- [ ] 1.3 Parameter 2026 für Kanton Bern und Bund erfassen, jeweils mit Quelle, Fundstelle und Abrufdatum, `verified_by` leer. Sandro prüft und setzt die Verifizierung in einem eigenen Commit
- [ ] 1.4 `catalog import` in Postgres und Katalog-API `GET /api/catalog/{year}` (nur verifizierte Parameter, Caching)

## Phase 2 – Regeln

- [ ] 2.1 Domain-Modell: `TaxpayerProfile`, `IDeductionRule`, `DeductionResult`, `TaxYearParameters`; Test-Infrastruktur für Fallbeispiele (`tests/cases/2026`)
- [ ] 2.2 Sandro schreibt die ersten 8 Fallbeispiele (Profile + erwartete Ergebnisse mit Fundstelle). Claude prüft nur Format und Vollständigkeit
- [ ] 2.3 Regeln Berufskosten: Fahrkosten, Verpflegung, Wochenaufenthalt, übrige Berufskosten, Nebenerwerb, Weiterbildung
- [ ] 2.4 Regeln Vorsorge: Säule 3a (inkl. Hinweis Nachzahlung), Einkauf Pensionskasse
- [ ] 2.5 Regeln Familie: Kinderabzug, Kinderdrittbetreuung, auswärtige Ausbildung, Alleinstehende mit eigenem Haushalt, Zweiverdienerabzug, Unterhaltsbeiträge
- [ ] 2.6 Regeln Versicherungen und Gesundheit: Versicherungsabzug, Krankheits- und Unfallkosten
- [ ] 2.7 Regeln Zuwendungen und Übriges: Vergabungen, Parteibeiträge, Unterstützungsabzug, Schuldzinsen, automatische Abzüge
- [ ] 2.8 Sandro ergänzt die Fallbeispiele auf mindestens 20; alle grün. Eigenschaftstests: Kein Betrag übersteigt seinen Höchstbetrag, keine Regel ohne Quelle

## Phase 3 – Fragebogen

- [ ] 3.1 `questions.yaml` für alle Regeln, Bedingungslogik im Client, Validierung, dass jede Regel ihre Fragen bekommt (AK-2.1, AK-2.4)
- [ ] 3.2 Fragebogen-UI: Fragekarten, Fortschritt, Zurück, Hilfetexte, Bearbeiten früherer Antworten (AK-2.2, AK-2.3, AK-2.5)
- [ ] 3.3 Fortschritt optional im Browser speichern und löschen (AK-2.6)

## Phase 4 – Auswertung

- [ ] 4.1 Auswertung mit den vier Gruppen, Ergebniskarten, Vergleich Kanton/Bund, Quellenlinks, Hinweis «keine Steuerberatung» (AK-3.1 bis AK-3.4)
- [ ] 4.2 Druckfreundliche Checkliste und PDF über den Browser (AK-4.1, AK-4.2)
- [ ] 4.3 E2E-Tests mit Playwright für die Personas aus spec.md, inkl. Test, dass keine Antworten an den Server gehen

## Phase 5 – Inhalte, Feedback, Rechtliches

- [ ] 5.1 Startseite, Seite «So funktioniert TaxBear» (Methodik, Quellen, Stand der Daten, Grenzen), Impressum, Datenschutzerklärung (Entwurf, Sandro prüft) (AK-1.1 bis AK-1.3, AK-7.1, AK-7.2)
- [ ] 5.2 Feedback «Fehler melden» und «Abzug fehlt» mit Rate-Limiting; Auslesen per CLI oder geschütztem Admin-Pfad (AK-5.1, AK-5.2)
- [ ] 5.3 Anonyme Tageszähler (AK-8.3)
- [ ] 5.4 Design-Feinschliff: eigenes Maskottchen, Farbwelt, Dark Mode optional; Barrierefreiheit mit axe prüfen, Lighthouse-Messung

## Phase 6 – Demo-Betrieb

- [ ] 6.1 `docker-compose.prod.yml` mit Caddy (TLS), Security-Headern, Rate-Limiting, Logs ohne Nutzerdaten (AK-8.1)
- [ ] 6.2 Tägliches Backup der DB, Wiederherstellung dokumentiert und getestet (AK-8.2)
- [ ] 6.3 Deployment auf einen Server (Anbieter wählt Sandro, idealerweise Hosting in der Schweiz), Domain, Anleitung im README
- [ ] 6.4 Usability-Test mit mindestens 3 Personen, Erkenntnisse als Issues; Prüfung durch eine Fachperson, falls möglich (spec.md, Offene Fragen)

## Phase 7 – Abschluss und Pflege

- [ ] 7.1 Abgleich mit der Wegleitung 2026, sobald publiziert; Katalog auf Status `published`
- [ ] 7.2 README: Screenshots, Architektur, Datenschutzkonzept, Regel- und Katalogmodell, Quellen, Hinweis auf den SDD-Workflow
- [ ] 7.3 Ablauf für ein neues Steuerjahr dokumentieren (Parameter kopieren, Quellen aktualisieren, Fallbeispiele anpassen, verifizieren, veröffentlichen)
