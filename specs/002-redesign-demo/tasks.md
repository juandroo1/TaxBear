# Tasks 002 – TaxBear: Redesign, Dark Mode und Demo

Immer nur einen Task gleichzeitig bearbeiten. Ein Task ist erst erledigt, wenn die Definition of Done in `CLAUDE.md` erfüllt ist. Erscheint die Wegleitung 2026 als PDF, hat Task 001/7.1 Vorrang (spec.md, Abschnitt 3).

## Phase 0 – Setup

- [x] 0.1 Spec 002 einrichten: `spec.md`, `plan.md` und `tasks.md`; CLAUDE.md und `/next-task` für mehrere Specs; Spec 001 ruht (Entscheidungsprotokoll von Spec 001); die Spec für Unternehmen ohne feste Nummer

## Phase 1 – Demo

- [ ] 1.1 Demo-Modus in der App: Hinweis «Demo» im Layout auf jeder Seite statt «Entwicklungsmodus»; Vermerk «Nicht geprüft»; `X-Robots-Tag: noindex, nofollow`; kein Steuerjahr ohne Fragekarten, die E2E-Tests für zwei Steuerjahre mit eingespieltem zweitem Katalog; Tests, README, CLAUDE.md und Plan 001 nachführen. `docker-compose.prod.yml` setzt `TAXBEAR_SHOW_UNVERIFIED` weiter fest auf `false`, bis Task 1.2 das Passwort bringt (AK-1.1 bis AK-1.3, AK-1.5, AK-1.7, AK-1.8; plan.md, Abschnitt 2)
- [ ] 1.2 Demo auf dem Server nur mit Passwort: `TAXBEAR_DEMO_PASSWORD`, Anmeldung nach HTTP Basic in der App, Ausnahmen `/health` und `POST /api/stats/event`, Fehlversuche begrenzt; `docker-compose.prod.yml` nimmt `TAXBEAR_SHOW_UNVERIFIED` aus `.env`, und hinter Caddy startet web mit nicht verifizierten Angaben nur mit Passwort; CI «Produktions-Stack prüfen» als Demo mit Passwort; E2E-Tests und Datenschutztest mit Passwort; README, `.env.example`, CLAUDE.md und Plan 001 nachführen (AK-1.4, AK-1.6, AK-1.8; plan.md, Abschnitt 2)
- [ ] 1.3 Demo auf dem Server: Sandro trägt in `.env` `TAXBEAR_SHOW_UNVERIFIED=true` und das Passwort ein; Update nach README, «Updates», Befehle auf dem Server nur mit Sandros Freigabe; von aussen auf Smartphone und Desktop durchlaufen; Ergebnis im Entscheidungsprotokoll

## Phase 2 – Redesign

- [ ] 2.1 Bestandsaufnahme und Entwurf: Bildschirmfotos aller Seiten und Zustände heute, auf 390, 768 und 1280 px, hell und dunkel; Entwurf als statische HTML-Seite ohne Dateien von Dritten in `specs/002-redesign-demo/entwurf/`: Farben, Schrift, Abstände, Formen, Symbole, Layout je Breite und alle Komponenten, hell und dunkel, mit Beary; Texte der Bedienung, die sich ändern, im Wortlaut. Sandro gibt den Entwurf frei. Kein Code der App (AK-3.1)
- [ ] 2.2 Grundlagen nach dem Entwurf: Variablen für Farben mit `light-dark()`, Schrift, Abstände, Formen, Schatten und Bewegung in `app.css`; Inhaltsbreite und Umbruchpunkte; `PaletteTests` für hell und dunkel; axe auf 390, 768 und 1280 px, je hell und dunkel; Bildschirmfotos als Artefakt der CI; Ladezeit gemessen (AK-2.6, AK-3.2, AK-3.4; plan.md, Abschnitte 3 und 5)
- [ ] 2.3 Umschalter für die Darstellung: «System», «Hell», «Dunkel» in der Kopfzeile, `theme.js`, kein Aufblitzen, Enhanced Navigation, andere Tabs; Datenschutzerklärung ergänzen (AK-2.1 bis AK-2.7; plan.md, Abschnitt 4)
- [ ] 2.4 Kopfzeile, Fussleiste, Startseite, «So funktioniert TaxBear», Datenschutz, Impressum und Fehlerseiten im neuen Design; Beary in beiden Darstellungen (AK-3.1 bis AK-3.5)
- [ ] 2.5 Fragebogen im neuen Design: Steuerjahr, Fragekarten, Themenwahl, Fortschritt, Hilfe, Fehler, «Deine Daten», Ende des Fragebogens; Ladeanzeige (AK-3.2 bis AK-3.7)
- [ ] 2.6 Auswertung im neuen Design: Übersicht der Gruppen, Ergebnis- und Tippkarten, Kanton und Bund, Vermerke, Meldeformular, «Deine Antworten» (AK-3.2 bis AK-3.5, AK-3.7)
- [ ] 2.7 Checkliste am Bildschirm und im Druck (AK-3.8)

## Phase 3 – Abschluss

- [ ] 3.1 Gesamtprüfung: axe auf allen Seiten und Zuständen, Tastatur, 400 % Zoom, Ladezeit A B A B gegen den Stand vor Task 2.2, Lighthouse der Startseite; Bildschirmfotos vorher und nachher im Pull Request; README mit Design, Darstellung und Demo (spec.md, Abschnitt 5)
- [ ] 3.2 Redesign auf den Demo-Server bringen, Befehle nur mit Sandros Freigabe, und dort auf Smartphone und Desktop prüfen
