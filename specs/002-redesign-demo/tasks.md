# Tasks 002 – TaxBear: Redesign, Dark Mode und Demo

Immer nur einen Task gleichzeitig bearbeiten. Ein Task ist erst erledigt, wenn die Definition of Done in `CLAUDE.md` erfüllt ist. Erscheint die Wegleitung 2026 als PDF, hat Task 001/7.1 Vorrang (spec.md, Abschnitt 3).

## Phase 0 – Setup

- [x] 0.1 Spec 002 einrichten: `spec.md`, `plan.md` und `tasks.md`; CLAUDE.md und `/next-task` für mehrere Specs; Spec 001 ruht (Entscheidungsprotokoll von Spec 001); die Spec für Unternehmen ohne feste Nummer
- [x] 0.2 Erweiterung um US-4, Fragebogen Schritt für Schritt: `spec.md` Version 0.2, Abschnitt 8 im Plan, Phase 4 in diesen Tasks; Sandro gibt sie frei (Entscheidungsprotokoll vom 2026-12-20)

## Phase 1 – Demo

- [x] 1.1 Demo-Modus: Hinweis «Demo» im Layout auf jeder Seite statt «Entwicklungsmodus»; Vermerk «Nicht geprüft»; `X-Robots-Tag: noindex, nofollow`; kein Steuerjahr ohne Fragekarten, die E2E-Tests für zwei Steuerjahre mit eingespieltem zweitem Katalog; `docker-compose.prod.yml` nimmt `TAXBEAR_SHOW_UNVERIFIED` aus `.env` statt fest `false`; CI «Produktions-Stack prüfen» als Demo; Tests, README, `.env.example`, CLAUDE.md und Plan 001 nachführen (AK-1.1 bis AK-1.6; plan.md, Abschnitt 2)
- [x] 1.2 Demo auf dem Server: Sandro trägt in `.env` `TAXBEAR_SHOW_UNVERIFIED=true` ein; Update nach README, «Updates», Befehle auf dem Server nur mit Sandros Freigabe; von aussen auf Smartphone und Desktop durchlaufen; Ergebnis im Entscheidungsprotokoll

## Phase 2 – Redesign

- [x] 2.1 Bestandsaufnahme und Entwurf: Bildschirmfotos aller Seiten und Zustände heute, auf 390, 768 und 1280 px, hell und dunkel; Entwurf als statische HTML-Seite ohne Dateien von Dritten in `specs/002-redesign-demo/entwurf/`: Farben, Schrift, Abstände, Formen, Symbole, Layout je Breite und alle Komponenten, hell und dunkel, mit Beary; Texte der Bedienung, die sich ändern, im Wortlaut. Sandro gibt den Entwurf frei. Kein Code der App (AK-3.1)
- [x] 2.2 Grundlagen nach dem Entwurf: Variablen für Farben mit `light-dark()`, Schrift, Abstände, Formen, Schatten und Bewegung in `app.css`; Inhaltsbreite und Umbruchpunkte; `PaletteTests` für hell und dunkel; axe auf 390, 768 und 1280 px, je hell und dunkel; Bildschirmfotos als Artefakt der CI; Ladezeit gemessen (AK-2.6, AK-3.2, AK-3.4; plan.md, Abschnitte 3 und 5)
- [x] 2.3 Umschalter für die Darstellung: «System», «Hell», «Dunkel» in der Kopfzeile, auf dem Smartphone ein Knopf, der weiterschaltet; `theme.js`, kein Aufblitzen, Enhanced Navigation, andere Tabs; Datenschutzerklärung ergänzen (AK-2.1 bis AK-2.7; plan.md, Abschnitt 4)
- [x] 2.4 Kopfzeile, Fussleiste, Startseite, «So funktioniert TaxBear», Datenschutz, Impressum und Fehlerseiten im neuen Design; Beary in beiden Darstellungen; diese Seiten aus dem Block «Übergang» in `app.css` nehmen (AK-3.1 bis AK-3.5)
- [x] 2.5 Fragebogen im neuen Design: Steuerjahr, Fragekarten, Themenwahl, Fortschritt, Hilfe als Symbol mit Blase, Fehler, «Deine Daten», Ende des Fragebogens; Ladeanzeige; den Fragebogen aus dem Block «Übergang» nehmen (AK-3.2 bis AK-3.7; plan.md, Abschnitt 3)
- [x] 2.6 Auswertung im neuen Design: Übersicht der Gruppen, Ergebnis- und Tippkarten zum Auf- und Zuklappen mit Kurzfassung, Kanton und Bund, Vermerke, Meldeformular, «Deine Antworten»; die Auswertung aus dem Block «Übergang» nehmen (AK-3.2 bis AK-3.5, AK-3.7; plan.md, Abschnitt 3)
- [x] 2.7 Checkliste am Bildschirm und im Druck; den Block «Übergang» in `app.css` löschen (AK-3.8)

## Phase 3 – Abschluss

- [x] 3.1 Gesamtprüfung: axe auf allen Seiten und Zuständen, Tastatur, 400 % Zoom, Ladezeit A B A B gegen den Stand vor Task 2.2, Lighthouse der Startseite; Bildschirmfotos vorher und nachher im Pull Request; README mit Design, Darstellung und Demo (spec.md, Abschnitt 5)
- [x] 3.2 Redesign auf den Demo-Server bringen, Befehle nur mit Sandros Freigabe, und dort auf Smartphone und Desktop prüfen
- [x] 3.3 Hilfe mit Touch in WebKit: Ein Tipp auf die offene Blase oder auf Text daneben schliesst sie auch in WebKit von Playwright (Befund aus Task 3.2); Maus und Tastatur unverändert; Tests in Chromium für das, was WebKit braucht, WebKit selbst lokal (plan.md, Abschnitt 3; Entscheidungsprotokoll vom 2026-12-20)
- [x] 3.4 Korrektur der Hilfe auf den Demo-Server bringen, Befehle nur mit Sandros Freigabe, und dort prüfen, auch mit WebKit (Entscheidungsprotokoll vom 2026-12-20). Das Ende von Spec 002 entfällt: Sie geht weiter (Entscheid Sandro vom 2026-12-20)

## Phase 4 – Fragebogen Schritt für Schritt (US-4)

- [x] 4.1 Entwurf ergänzen: Ladeanzeige mit Beary; ein Schritt mit einer Frage je Fragetyp, Themenwahl und Folgefrage; Fortschritt; Knöpfe mit «Weiter» unten rechts; Auswertung und Checkliste mit offenen Fragen. Je auf 390, 768 und 1280 px, hell und dunkel, mit den Texten der Bedienung im Wortlaut. Sandro gibt den Entwurf frei. Kein Code der App (AK-3.1, AK-4.1 bis AK-4.5)
- [x] 4.2 «Weiter» unten rechts: die Knöpfe der Karte zum Steuerjahr und der Fragekarten nach dem Entwurf, Reihenfolge für Tab und Eingabetaste; Tests (AK-4.5; plan.md, Abschnitt 8)
- [x] 4.3 Ladeanzeige mit Beary: Markup und CSS mit Bewegung und «Bewegung reduzieren»; Tests und Ladezeit (AK-4.1; plan.md, Abschnitt 8)
- [x] 4.4 Eine Frage je Schritt: Schritte in `QuestionnaireSession`, Prüfung und Vorgaben je Schritt, Fortschritt, Fokus auf der Frage, gespeicherte Stände von vorher, «Ändern» in «Deine Antworten», Ablauf der Drehbücher in den E2E-Tests; Tests (AK-4.2, AK-4.3, AK-4.6; plan.md, Abschnitt 8)
- [x] 4.5 Zur Auswertung nach jeder Frage: ab den Karten für den Haushalt; offene Fragen als «weiss nicht» in `TaxBear.Domain`; «Noch nicht beantwortet» und der Hinweis mit «Fragebogen fortsetzen» in Auswertung und Checkliste; Vergleich mit allen Antworten für alle Fallbeispiele; Label `fachlich` (AK-4.4; plan.md, Abschnitt 8)
- [x] 4.6 Gesamtprüfung wie Task 3.1 für US-4: axe auf allen Seiten und in allen Zuständen, Tastatur, 400 % Zoom, Ladezeit A B A B gegen den Stand vor Task 4.2, Lighthouse der Startseite; Bildschirmfotos vorher und nachher; README (spec.md, Abschnitt 5)
- [x] 4.7 US-4 auf den Demo-Server bringen, Befehle nur mit Sandros Freigabe, und dort prüfen, auch mit WebKit; Ende von Spec 002 (Entscheidungsprotokoll vom 2026-12-22)
