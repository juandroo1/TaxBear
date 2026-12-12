# Tasks 001 – TaxBear: Natürliche Personen Kanton Bern

Immer nur einen Task gleichzeitig bearbeiten. Ein Task ist erst erledigt, wenn die Definition of Done in `CLAUDE.md` erfüllt ist. Wartet ein Task auf eine Quelle, die noch nicht erschienen ist, geht es mit dem nächsten offenen Task weiter.

## Phase 0 – Setup

- [x] 0.1 Repo-Grundgerüst: Solution mit den Projekten gemäss CLAUDE.md, `global.json`, `Directory.Build.props` (Nullable, TreatWarningsAsErrors), `Directory.Packages.props`, `.editorconfig` und `.gitattributes` (LF), `.gitignore`, `.env.example`, README-Skelett, Lizenz MIT. Architekturtests für Projektstruktur, Abhängigkeiten und zentrale Build-Einstellungen. Öffentliches GitHub-Repo anlegen und den ersten Stand auf `main` pushen (Ausnahme vom Branch-Prinzip, da `main` noch nicht existiert). Danach `main` schützen (nur per Pull Request, kein Force-Push, gilt auch für Admins) und das Label `fachlich` anlegen
- [x] 0.2 Blazor Web App (Static SSR + Interactive WebAssembly) mit leerer Startseite, leerer interaktiver Fragebogen-Seite und `GET /health`; Security-Header inkl. Content-Security-Policy als Middleware; Dockerfile (Non-Root, Healthcheck ohne Zusatzwerkzeuge im Image), `docker-compose.yml` mit `db` (lokal auf 127.0.0.1:5433) und `web`, Healthchecks, `.dockerignore`. Nachweise: Release-Publish mit Trimming ohne Warnungen, die CSP blockiert im Browser nichts, der Zustand übersteht den Wechsel zu einer statischen Seite und zurück, Baseline der Ladezeit unter Drosselung (spec.md, Abschnitt 6)
- [x] 0.3 EF Core mit Npgsql, erste Migration für `feedback` und `daily_stats` (plan.md, Abschnitt 5), automatisch beim Start von `web`; lokale Verbindung für `dotnet run` ohne Secrets im Repo
- [x] 0.4 GitHub Actions: Build, Format (auch `tests/TaxBear.E2E`, das nicht in der Solution liegt), Tests, Compose-Build, Start des Stacks und Healthcheck; danach die grüne CI als Pflicht für `main` einrichten

## Phase 1 – Quellen und Katalog

- [x] 1.1 Quellen beschaffen und archivieren (SHA-256, Kopie ausserhalb des Repos, Web-Archiv-Link): «Abzüge 2026 auf einen Blick», Wegleitung (2025 bzw. 2026), ESTV-Rundschreiben 2026, Quelle zur 3a-Nachzahlung, Quellen zur Familienbesteuerung, Quellen für Selbständige, Nichterwerbstätige und Rentner. Bundesquellen und alle Quellen, die nicht in plan.md stehen, Sandro zur Freigabe vorlegen
- [x] 1.1b Steuerjahr 2027: Umfang in spec.md, plan.md, tasks.md und CLAUDE.md festhalten; die Quellen 2027, die es schon gibt, beschaffen und archivieren wie in 1.1; DBG, StG und BVV 3 mit den Fassungen 2026 vergleichen, Ergebnis ohne Beträge in plan.md, Abschnitt 4b
- [x] 1.2 Abzugsliste präzisieren, Teil Erwerb und Allgemeines: Berufskosten (inkl. Schicht- und Nachtarbeit, Wochenaufenthalt), Vorsorge, Versicherungen, Krankheits- und behinderungsbedingte Kosten, Zuwendungen, Schuldzinsen, automatische Abzüge, Nichterwerbstätige und Rentner. Je Abzug in `abzuege.md` (Entscheidungsprotokoll vom 2026-12-10): Ort in der Steuererklärung, Ziffer der Veranlagungsverfügung, Bedingungen, Belege, Bezug (Person, Haushalt, Kind), Steuerart. Je Abzug auch festhalten, was sich 2027 ändert (plan.md, Abschnitt 4b). Unklarheiten als Fragen an Sandro
- [x] 1.3 Abzugsliste präzisieren, Teil Familie: alle Zivilstände, unverheiratete Eltern, gemeinsame Sorge und geteilte Obhut, Unterhaltsbeiträge, Zuordnung von Kinderabzug, Drittbetreuung, Versicherungsabzug je Kind und Alleinstehendenabzug. Dazu die Fragen 2, 5 und 10 aus `abzuege.md` (Teil Erwerb und Allgemeines). Je Abzug in `abzuege.md` wie in Task 1.2, auch was sich 2027 ändert. Unklarheiten als Fragen an Sandro
- [x] 1.4 Abzugsliste präzisieren, Teil Selbständige: Säule 3a ohne Pensionskasse, freiwillige berufliche Vorsorge und Einkauf, Sozialversicherungsbeiträge, Checkliste Geschäftsaufwand (Posten, Bedingungen, Belege, Quellen). Dazu die TaxInfo-Seiten «Ausbildungskosten im Studium und in der Berufslehre» und «Zweitausbildungen» zur Freigabe vorlegen und auswerten (Frage 16 aus `abzuege.md`, Teil Familie). Je Abzug in `abzuege.md` wie in Task 1.2, auch was sich 2027 ändert. Unklarheiten als Fragen an Sandro
- [x] 1.5 Katalogformat: JSON-Schemas für `catalog`, `parameters`, `questions`, `deductions`; Lader und `catalog validate` (Schema, Referenzen, Quellen mit Prüfsumme, nur Quellen aus dem Register des eigenen Steuerjahrs, Verifizierungen mit gültigem Fingerprint); mehrere Steuerjahre (`catalog/<jahr>`); Jahr der Wegleitung beim Ort in der Steuererklärung (AK-3.2, AK-6.5); `catalog fingerprint` als Hilfe für Sandro
- [x] 1.6 Parameter und Abzugsangaben 2026 erfassen, Teil Erwerb und Allgemeines (Kanton und Bund): Abschnitte A bis H von `abzuege.md` mit ganzen Einträgen, jeweils mit Quelle, Fundstelle, Prüfsumme und Abrufdatum, Verifizierung leer. Sandro prüft und setzt die Verifizierung in einem eigenen Commit auf dem PR-Branch
- [x] 1.7 Parameter und Abzugsangaben 2026 erfassen, Teil Familie: Abschnitte I bis K von `abzuege.md` (wie 1.6)
- [x] 1.8 Parameter und Abzugsangaben 2026 erfassen, Teil Selbständige: Abschnitt L von `abzuege.md` und «Beiträge an die 2. Säule, die nicht im Lohnausweis stehen» (wie 1.6)
- [x] 1.8b Säule 3a: Quelle je Steuerhoheit. Fünf Angaben, die sich nur auf das Kreisschreiben Nr. 18a stützen, bekommen eine Quelle des Kantons oder gelten nur für den Bund; danach prüft `catalog validate` für alle Einträge, dass jede Angabe für jede ihrer Steuerhoheiten eine Quelle dieser Steuerhoheit nennt (Entscheidungsprotokoll vom 2026-12-11)
- [x] 1.8c Unterschiede zwischen Kanton und Bund kennzeichnen: Der Katalog kennzeichnet die belegten Unterschiede (in `abzuege.md` je Abzug unter «Unterschiede Kanton und Bund»), nur sie lösen in der App den Vermerk «Kanton und Bund unterschiedlich» aus (AK-3.3); Angaben, die nur die Quellen einer Steuerhoheit nennen, zeigt die App mit einem Vermerk wie bei Frage 21. Vor der Verifizierung der Abzüge (Entscheidungsprotokoll vom 2026-12-11)
- [x] 1.9 Katalog-API `GET /api/catalog/{year}` für jedes angebotene Steuerjahr: liest die Dateien aus dem Image, validiert beim Start, liefert nur vollständig verifizierte Abzüge (lokal mit `TAXBEAR_SHOW_UNVERIFIED=true` alles, markiert), Caching. Festlegen, wie die App die angebotenen Jahre bestimmt (heute `TAXBEAR_PUBLIC_YEAR` mit einem Jahr), und `.env.example` anpassen
- [x] 1.10 Quellen 2027 nachführen: Quellen ohne Jahr aus dem Register 2026 prüfen (gelten sie 2027 noch?) und ins Register 2027 übernehmen; Unterlagen für 2027 archivieren, die schon vorliegen. Neue Quellen Sandro zur Freigabe vorlegen. Was die Wegleitung 2026 braucht, übernimmt Task 7.1, die Wegleitung 2027 der ESTV zu Formular 2a Task 7.5 (Entscheidungsprotokoll vom 2026-12-11)

Task 1.11 steht jetzt nach Task 7.1 in Phase 7 (Entscheidungsprotokoll vom 2026-12-11).

## Phase 2 – Regeln

- [x] 2.1 Domain-Modell: `TaxpayerProfile` (Haushalt, Personen, Kinder, unterstützte Personen, dreiwertige Antworten, abgeleitete Grössen), `IDeductionRule`, `RuleEvaluation` und `ResultLine` (Steuerhoheit, Steuerart, Bezug, Status), `TaxYearParameters` (Art, Einheit, Bezug), Bedingungslogik ohne Reflection. Test-Infrastruktur für Fallbeispiele mit Abdeckungsprüfung (`tests/cases/<jahr>`), Test mit erfundenem Folgejahr (AK-6.3). Vom Antwortmodell nur das Gerüst; die übrigen Felder folgen in Task 2.1b (Entscheidungsprotokoll vom 2026-12-11)
- [x] 2.1b Antwortmodell vervollständigen: alle Felder aus plan.md, Abschnitt 3 («Antworten»), und `abzuege.md`, z. B. Arbeitsweg, Verpflegung, Wochenaufenthalt, Weiterbildung, Vorsorge, Einkommenszahlen, Versicherungen und Gesundheit, Familie und unterstützte Personen, Zuwendungen, Selbständige; abgeleitete Grössen, die Bedingungen brauchen; `tests/cases/README.md` mit der Liste aller Felder, ein Test hält sie mit dem Register gleich (Entscheidungsprotokoll vom 2026-12-11)
- [x] 2.2 Die ersten 8 Fallbeispiele (Profile und erwartete Ergebnisse mit Fundstelle): Claude erfasst die Profile und leitet die erwarteten Ergebnisse aus den Quellen her, Sandro prüft und bestätigt sie (Entscheidungsprotokoll vom 2026-12-12)
- [x] 2.3 Regeln Berufskosten: Fahrkosten, Verpflegung, Schicht- und Nachtarbeit, Wochenaufenthalt (Verpflegung, Unterkunft, Heimfahrten), übrige Berufskosten, Nebenerwerb, Weiterbildung
- [ ] 2.4 Regeln Vorsorge: Säule 3a (mit und ohne Pensionskasse, Nachzahlung), Einkauf Pensionskasse; Beschreibung von `person.self_employment_income` schärfen: nach Abzug der persönlichen Beiträge an AHV, IV und EO (abzuege.md, Frage 27)
- [ ] 2.5 Regeln Familie I: Kinderabzug (inkl. Vermögen), Kinderdrittbetreuung, auswärtige Ausbildung, Alleinstehende mit eigenem Haushalt, Abzug für Verheiratete (inkl. Vermögen), Zweiverdienerabzug; TaxInfo «Zweiverdienerabzug» ins Register aufnehmen und die Grundlage der 2 Prozent beim Kanton klären (abzuege.md, Frage 26); im Eintrag `kinderdrittbetreuung` ergänzen, dass bei alternierender Obhut die Voraussetzungen für beide Elternteile erfüllt sein müssen (TaxInfo «Kinderdrittbetreuungskosten», Ziffer 3.2; abzuege.md, Frage 25)
- [ ] 2.6 Regeln Familie II: getrennte, geschiedene und unverheiratete Eltern, geteilte Obhut, Unterhaltsbeiträge
- [ ] 2.7 Regeln Versicherungen und Gesundheit: Versicherungsabzug, Krankheits- und Unfallkosten, behinderungsbedingte Kosten; Beschreibung von `household.net_income_be` und `household.net_income_ch` schärfen: vor Abzug der Krankheits- und Unfallkosten und der Vergabungen (abzuege.md, Frage 28)
- [ ] 2.8 Regeln Zuwendungen und Übriges: Vergabungen, Parteibeiträge, Unterstützungsabzug, Schuldzinsen, allgemeiner Abzug, Abzug für kleine bis mittlere Einkommen
- [ ] 2.9 Regeln Nichterwerbstätige und Rentner
- [ ] 2.10 Regeln Selbständige: Vorsorge, Sozialversicherungsbeiträge, Checkliste Geschäftsaufwand
- [ ] 2.11 Sandro ergänzt die Fallbeispiele auf mindestens 30; alle grün, Abdeckung erfüllt. Eigenschaftstests: Kein Betrag übersteigt seinen Höchstbetrag, keine Regel ohne Quelle

Die Tasks 2.12 und 2.13 stehen jetzt nach Task 1.11 in Phase 7 (Entscheidungsprotokoll vom 2026-12-11).

## Phase 3 – Fragebogen

- [ ] 3.1 `questions.yaml` für alle Regeln: Einstieg (Steuerjahr, Steuerpflicht, Zivilstand, Erwerbssituation je Person) mit Hinweis und Ende, falls TaxBear nicht passt; Themenwahl; Wiederholung pro Person und Kind; «Weiss nicht»; Bedingungslogik im Client; Validierung, dass jede Regel ihre Fragen bekommt; festlegen, wie Fragen laufen, deren Bedingungen einen Parameter nennen, der öffentlich fehlt, weil er nicht verifiziert ist (AK-2.1, AK-2.4, AK-2.7, AK-2.8; Entscheidungsprotokoll vom 2026-12-11)
- [ ] 3.2 Fragebogen-UI auf einer interaktiven Seite: Fragekarten, Themenwahl, Fortschritt, Zurück, Hilfetexte, Bearbeiten früherer Antworten; Zustand im Client und im sessionStorage; Kataloge aller angebotenen Steuerjahre laden und Steuerjahr wählen (AK-2.2, AK-2.3, AK-2.5, AK-2.6, AK-2.8)
- [ ] 3.3 Fortschritt mit Zustimmung im localStorage speichern; «Daten löschen» für beide Speicher (AK-2.6)

## Phase 4 – Auswertung

- [ ] 4.1 Auswertung mit den vier Gruppen, Ergebniskarten mit Zeilen je Person und Kind, Vergleich Kanton/Bund (inkl. Vermögen beim Kanton), Ort in der Steuererklärung (mit Vermerk «gemäss Wegleitung <Vorjahr>», wo nötig) und Ziffer der Veranlagungsverfügung, Steuerjahr, Quellenlinks, Checkliste Geschäftsaufwand für Selbständige, Hinweis «keine Steuerberatung»; Berechnungsweg aus `calculations` mit Werten und Einheiten, Texte für «Bitte prüfen» aus `messages` und je offene Antwort («weiss nicht») die Frage dazu (Entscheidungsprotokoll vom 2026-12-12, Task 2.3) (AK-3.1 bis AK-3.5)
- [ ] 4.2 Druckfreundliche Checkliste mit Steuerjahr und PDF über den Browser (AK-4.1, AK-4.2)
- [ ] 4.3 E2E-Tests mit Playwright für die Personas 1 bis 4 und den Referenzfall: Fragekarten zählen (AK-2.4), Wahl des Steuerjahrs; Datenschutztest mit eindeutigen Testwerten (alle Requests inkl. WebSocket, keine SignalR-Verbindung, nur eigener Origin); Ladezeitmessung als Bericht, ohne die CI abzubrechen

## Phase 5 – Inhalte, Feedback, Rechtliches

- [ ] 5.1 Startseite, Seite «So funktioniert TaxBear» (Methodik, Quellen, Stand der Daten je Steuerjahr, Grenzen), Impressum, Datenschutzerklärung (Entwurf, Sandro prüft) (AK-1.1 bis AK-1.3, AK-7.1, AK-7.2)
- [ ] 5.2 Feedback «Fehler melden» und «Abzug fehlt» mit Rate-Limiting und dem Hinweis «keine persönlichen Angaben»; Auslesen und Erledigt-Markieren per CLI; Rate-Limiting auch für die Katalog-API (AK-5.1, AK-5.2, AK-8.1; Entscheidungsprotokoll vom 2026-12-11)
- [ ] 5.3 Anonyme Tageszähler (AK-8.3)
- [ ] 5.4 Design-Feinschliff: eigenes Maskottchen, Farbwelt, Dark Mode optional; axe-Prüfung aller Seiten ohne Befunde «critical» und «serious»; Lighthouse-Messung der Startseite; Ladezeit des Fragebogens (spec.md, Abschnitt 6)

## Phase 6 – Demo-Betrieb

- [ ] 6.1 `docker-compose.prod.yml` mit Caddy (TLS, keine Access-Logs mit IP-Adressen), Forwarded Headers für das Rate-Limiting der App, HSTS, Logs ohne Nutzerdaten, `TAXBEAR_SHOW_UNVERIFIED=false` fest (AK-8.1)
- [ ] 6.2 Tägliches Backup der DB, Wiederherstellung dokumentiert und getestet (AK-8.2)
- [ ] 6.3 Deployment auf einen Server (Anbieter wählt Sandro, idealerweise Hosting in der Schweiz), Domain, Anleitung im README
- [ ] 6.4 Usability-Test mit mindestens 3 Personen, Erkenntnisse als Issues; Prüfung durch eine Fachperson, falls möglich (spec.md, Offene Fragen)

## Phase 7 – Abschluss und Pflege

- [ ] 7.1 Abgleich mit der Wegleitung 2026, sobald publiziert: Ort in der Steuererklärung und die vier Werte, die der Katalog 2026 bis dahin leer lässt (Entscheidungsprotokoll vom 2026-12-11); die Wegleitung 2026 auch ins Register 2027 als vorläufige Quelle für den Ort in der Steuererklärung 2027; die Angaben des Katalogs 2026 prüfen, die nur die Wegleitung 2025 als Quelle haben und als einseitig gekennzeichnet sind (Arbeitstage, Unterbruch zwischen zwei Arbeitseinsätzen, Mehraufwand mit dem öffentlichen Verkehr, Kochgelegenheit beim Wochenaufenthalt), und die Berechnungsgrundlage der Pauschale beim Nebenerwerb (Task 1.8c; aus Task 1.10); Katalog auf Status `published`
- [ ] 1.11 Parameter und Abzugsangaben 2027 erfassen (wie 1.6 bis 1.8); Grundlage plan.md, Abschnitt 4b. Zurückgestellt aus Phase 1: erst wenn Sandro den Katalog 2026 verifiziert hat und die Wegleitung 2026 in den Registern steht (Task 7.1; Entscheidungsprotokoll vom 2026-12-11)
- [ ] 2.12 Regeln für die Änderungen 2027, die mehr als Beträge betreffen (plan.md, Abschnitt 4b), z. B. Abzug vom Vermögen für Alleinstehende beim Kanton; mit Fallbeispielen (zurückgestellt aus Phase 2, nach Task 1.11)
- [ ] 2.13 Fallbeispiele 2027: Claude übernimmt die Profile aus 2026, Sandro leitet die erwarteten Werte mit den Quellen 2027 her; mindestens 30, alle grün, Abdeckung je Steuerhoheit erfüllt (zurückgestellt aus Phase 2, nach Task 1.11)
- [ ] 7.2 README: Screenshots, Architektur, Datenschutzkonzept, Regel- und Katalogmodell, Quellen, Hinweis auf den SDD-Workflow
- [ ] 7.3 Ablauf für ein neues Steuerjahr dokumentieren (Ordner kopieren, Quellen aktualisieren und archivieren, Fallbeispiele anpassen, verifizieren, veröffentlichen)
- [ ] 7.4 Katalog 2027 auf Status `published`, sobald seine Angaben mit Quellen 2027 verifiziert sind; Ort in der Steuererklärung bis zur Wegleitung 2027 mit Vermerk «gemäss Wegleitung 2026»
- [ ] 7.5 Abgleich mit der Wegleitung 2027, sobald publiziert; Vermerk «gemäss Wegleitung 2026» entfernen; die Wegleitung 2027 der ESTV zu Formular 2a ins Register 2027 (aus Task 1.10); prüfen, ob der Kanton bei Krankheits- und Unfallkosten, behinderungsbedingten Kosten und Heimkosten KS 11a folgt (Entscheidungsprotokoll vom 2026-12-11)
- [ ] 7.6 Ort in TaxMe-Online je Abzug (Wunsch von Sandro; spec.md, Offene Fragen): Sandro prüft, ob er Zugang zu TaxMe-Online hat, und schickt Bildschirmfotos der Navigation ohne persönliche Daten. Claude überträgt die Pfade in ein eigenes Feld der Abzugsangaben, mit der TaxMe-Version (Steuerjahr); die Bildschirmfotos kommen mit Prüfsumme ins Archiv ausserhalb des Repos. Sandro verifiziert die Pfade wie alle Angaben. Das Feld ergänzt den Ort gemäss Wegleitung; fehlt es, zeigt TaxBear den Abzug trotzdem. Zu Beginn die Anforderung in spec.md festhalten und in CLAUDE.md, wie Pfade aus der TaxMe-Version des Vorjahrs vermerkt werden (wie «gemäss Wegleitung <Vorjahr>»)
