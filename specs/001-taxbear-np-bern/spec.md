# Spec 001 – TaxBear: Privatpersonen Kanton Bern

Status: Entwurf · Version 0.1

## 1. Problem

Viele Privatpersonen im Kanton Bern füllen ihre Steuererklärung selbst aus und lassen dabei Abzüge liegen, weil sie nicht wissen, dass es sie gibt, oder weil die Bedingungen in der Wegleitung schwer zu finden sind. Typische Beispiele: Fahrkosten mit dem Velo, Weiterbildungskosten, Kinderdrittbetreuung, Spenden, Krankheitskosten über der Selbstbehaltsgrenze, Einkäufe in die Pensionskasse oder Nachzahlungen in die Säule 3a. Die offizielle Wegleitung ist vollständig, aber nach Formularziffern aufgebaut, nicht nach der Lebenssituation einer Person.

## 2. Ziel

Eine Web-App, die in höchstens fünf Minuten mit einfachen Fragen die Lebenssituation erfasst und danach eine persönliche Liste der möglichen Abzüge zeigt:

- für die Kantons- und Gemeindesteuern Kanton Bern und für die direkte Bundessteuer, nebeneinander,
- mit Bedingungen, Maximalbeträgen, benötigten Belegen und der Ziffer in der Steuererklärung,
- optional mit dem abziehbaren Betrag, wenn die Person ihre eigenen Beträge eingibt,
- mit Quellenangabe für jeden Abzug.

Version 1 ist eine kostenlose, öffentliche Demo für das Steuerjahr 2026. Die Daten der Nutzerinnen bleiben im Browser.

## 3. Zielgruppe

- Unselbständig erwerbende Privatpersonen mit Wohnsitz im Kanton Bern, ledig oder verheiratet, mit oder ohne Kinder, die ihre Steuererklärung selbst ausfüllen (z. B. mit TaxMe-Online).
- Persona 1: Nina, 27, ledig, Pflegefachfrau in Thun, pendelt mit dem Zug nach Bern, macht eine Weiterbildung und zahlt in die Säule 3a ein.
- Persona 2: Marco und Lea, 38 und 36, verheiratet, beide berufstätig, zwei Kinder in der Kita, wohnen in Köniz, haben eine Hypothek und spenden regelmässig.
- Nicht im Fokus von Version 1: Selbständigerwerbende (Teilunterstützung, siehe Nicht-Ziele), Personen mit Wohnsitz ausserhalb des Kantons, quellenbesteuerte Personen.

## 4. User Stories und Akzeptanzkriterien

### US-1 Einstieg
- AK-1.1: Die Startseite erklärt in drei Sätzen, was TaxBear macht, für wen es gedacht ist und dass es keine Steuerberatung ist.
- AK-1.2: Sie zeigt, für welches Steuerjahr die Angaben gelten («Steuerjahr 2026, Steuererklärung 2027») und den Stand der Daten (Datum der letzten Prüfung).
- AK-1.3: Ein Hinweis erklärt, dass Antworten den Browser nicht verlassen.

### US-2 Fragebogen
- AK-2.1: Der Fragebogen ist adaptiv: Fragen erscheinen nur, wenn sie für die bisherigen Antworten relevant sind (z. B. Fragen zur Kinderbetreuung nur mit Kindern).
- AK-2.2: Pro Bildschirm eine Frage oder eine kleine Gruppe zusammengehöriger Fragen, mit Fortschrittsanzeige, Zurück-Funktion und Hilfetext («Warum fragen wir das?»).
- AK-2.3: Beträge sind immer optional. Ohne Beträge zeigt die Auswertung Bedingungen und Maximalbeträge, mit Beträgen zusätzlich den abziehbaren Betrag.
- AK-2.4: Eine typische Person kommt mit höchstens 25 Fragen durch, eine Person ohne Spezialfälle mit höchstens 12.
- AK-2.5: Antworten lassen sich jederzeit ändern; die Auswertung aktualisiert sich entsprechend.
- AK-2.6: Auf Wunsch wird der Fortschritt im Browser gespeichert und kann dort wieder gelöscht werden.

### US-3 Auswertung
- AK-3.1: Die Auswertung gruppiert die Abzüge in:
  1. «Wahrscheinlich möglich»: Abzüge, deren Bedingungen nach den Antworten erfüllt sind und die man selbst geltend machen muss.
  2. «Bitte prüfen»: Abzüge, deren Bedingungen teilweise erfüllt oder unklar sind, mit der offenen Frage.
  3. «Erhältst du automatisch»: Abzüge, die die Steuerverwaltung selbst gewährt (z. B. allgemeiner Abzug), zur Information.
  4. «Tipp fürs nächste Jahr»: Handlungsmöglichkeiten, die erst für ein späteres Steuerjahr wirken (z. B. Säule 3a einzahlen).
- AK-3.2: Jeder Abzug zeigt: Titel, kurze Erklärung, Bedingungen, Maximalbetrag oder Berechnungsweise für Kanton und Bund, falls Beträge eingegeben wurden den abziehbaren Betrag für Kanton und Bund, benötigte Belege, Ziffer in der Steuererklärung des Kantons Bern und einen Link zur offiziellen Quelle.
- AK-3.3: Unterscheiden sich Kanton und Bund (z. B. andere Höchstbeträge), ist das klar sichtbar.
- AK-3.4: Die Auswertung enthält den Hinweis, dass sie keine Steuerberatung ist und die Steuerverwaltung abschliessend entscheidet.

### US-4 Export
- AK-4.1: Die Auswertung lässt sich als druckfreundliche Checkliste anzeigen und über den Browser als PDF speichern.
- AK-4.2: Die Checkliste enthält pro Abzug Titel, Ziffer, Belege zum Abhaken und die Quelle, aber keine Angaben zur Person ausser den eingegebenen Beträgen.

### US-5 Feedback
- AK-5.1: Zu jedem Abzug gibt es «Fehler melden» und auf der Auswertung «Abzug fehlt». Gespeichert werden nur Text, betroffene Regel und Zeitpunkt.
- AK-5.2: Feedback lässt sich von Sandro über einen geschützten Bereich oder per CLI auslesen.

### US-6 Katalog und Aktualität
- AK-6.1: Jeder angezeigte Betrag stammt aus einem Parameter mit Quelle, Fundstelle, Abrufdatum und Verifizierungsvermerk.
- AK-6.2: Regeln mit unverifizierten Parametern werden in der öffentlichen App nicht angezeigt.
- AK-6.3: Ein Steuerjahr lässt sich ergänzen, ohne C#-Code zu ändern, solange sich nur Beträge ändern.

### US-7 Rechtliches und Vertrauen
- AK-7.1: Seiten «Impressum», «Datenschutz» und «So funktioniert TaxBear» (Methodik, Quellen, Grenzen) sind von jeder Seite erreichbar.
- AK-7.2: Die App nutzt keine Cookies ausser technisch notwendigen und lädt keine Ressourcen von Drittanbietern.

### US-8 Betrieb der Demo
- AK-8.1: Die Demo läuft als Docker-Stack auf einem Server mit TLS, Security-Headern und Rate-Limiting für API und Feedback.
- AK-8.2: Die Datenbank wird täglich gesichert; eine Wiederherstellung ist dokumentiert und einmal getestet.
- AK-8.3: Anonyme Nutzungszahlen (Anzahl gestarteter und abgeschlossener Fragebogen pro Tag) sind ohne Personenbezug verfügbar.

## 5. Umfang der Abzüge (Steuerjahr 2026)

Grundlage ist die Übersicht «Abzüge 2026 auf einen Blick» der Steuerverwaltung des Kantons Bern sowie die Wegleitung natürliche Personen. Version 1 umfasst:

**Selbst geltend zu machen**
- Säule 3a (mit und ohne Pensionskasse), inkl. Hinweis auf die ab 2026 möglichen Nachzahlungen für Beitragslücken
- Einkäufe in die Pensionskasse (2. Säule)
- Fahrkosten Arbeitsweg (öffentlicher Verkehr, Velo/E-Bike/Mofa, Auto, Motorrad)
- Auswärtige Verpflegung und Verpflegung bei Wochenaufenthalt
- Übrige Berufskosten (Pauschale) und Berufskosten Nebenerwerb
- Berufsorientierte Aus- und Weiterbildungskosten
- Kinderdrittbetreuungskosten
- Abzug für auswärtige Ausbildung der Kinder (Kanton)
- Versicherungsprämien und Sparzinsen (Versicherungsabzug)
- Selbst getragene Krankheits- und Unfallkosten (über dem Selbstbehalt)
- Vergabungen (Spenden an gemeinnützige Organisationen)
- Mitgliederbeiträge und Zuwendungen an politische Parteien
- Unterstützungsabzug
- Unterhaltsbeiträge (Alimente) an getrennte oder geschiedene Ehegatten und für minderjährige Kinder
- Private Schuldzinsen

**Automatisch gewährt (zur Information)**
- Allgemeiner Abzug, Abzug für Verheiratete, Zweiverdienerabzug, Kinderabzug, Abzug für Alleinstehende mit eigenem Haushalt, Abzug für kleine bis mittlere Einkommen (Kanton)

Die vollständige Liste mit Ziffern steht in plan.md, Abschnitt 4. Massgebend sind die offiziellen Quellen; Abweichungen werden dort korrigiert, nicht hier.

## 6. Qualitätsziele

| Ziel | Messung |
|---|---|
| Fachliche Korrektheit | Alle Fallbeispiele (mind. 20, von Sandro aus der Wegleitung hergeleitet) liefern genau die erwarteten Abzüge und Beträge |
| Nachvollziehbarkeit | 100 % der angezeigten Beträge haben Quelle und Verifizierungsvermerk (automatisch geprüft) |
| Dauer | Median unter 5 Minuten im Usability-Test mit mindestens 3 Personen |
| Barrierefreiheit | Keine kritischen Befunde in einer automatischen axe-Prüfung; Bedienung nur mit Tastatur möglich |
| Performance | Erste Seite in unter 2 s auf einem Mittelklasse-Smartphone mit 4G (Lighthouse) |
| Datenschutz | Kein Request an den Server enthält Antworten (automatisierter Test im E2E) |

## 7. Nicht-Ziele (Version 1)

- Keine Berechnung der Steuerschuld oder der Steuerersparnis in Franken.
- Kein Ausfüllen oder Einreichen der Steuererklärung, kein Import aus TaxMe, kein Upload von Belegen.
- Keine Benutzerkonten, keine Zahlungen, kein Premium-Modell.
- Keine Unternehmen und keine Selbständigerwerbenden (ausser der Hinweis auf den höheren 3a-Betrag ohne Pensionskasse).
- Keine Liegenschaftsabzüge (Unterhaltskosten, Eigenmietwert), nur Hinweis, dass es sie gibt und wo sie stehen.
- Keine anderen Kantone.
- Kein Französisch in Version 1 (Texte und Struktur sind aber dafür vorbereitet).
- Keine KI-Funktionen.

## 8. Offene Fragen

- Markenrecht: Ist «TaxBear» frei (Swissreg, Domain)? Vor der öffentlichen Demo klären.
- Fachliche Prüfung: Kann eine Fachperson (Treuhänder/in) den Katalog vor dem Livegang einmal prüfen?
- Wegleitung 2026: Sobald publiziert, Texte und Bedingungen damit abgleichen (bis dahin gilt laut Steuerverwaltung die Wegleitung 2025 sinngemäss).
- Liegenschaftsabzüge als Erweiterung für Spec 001.1?
- Geschätzte Steuerersparnis (z. B. über einen Grenzsteuersatz) als spätere Funktion? Rechtlich und fachlich heikel.
- Französisch und weitere Kantone als eigene Specs?
- Premium für Unternehmen (Spec 002): Benutzerkonten, Zahlungen, juristische Personen. Welche Annahmen muss Version 1 schon treffen, damit das später ohne Umbau geht? (siehe plan.md, Abschnitt 9)
