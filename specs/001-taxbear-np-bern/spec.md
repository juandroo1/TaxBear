# Spec 001 – TaxBear: Natürliche Personen Kanton Bern

Status: Entwurf · Version 0.3 (Steuerjahr 2027 ergänzt am 2026-12-10, Entscheide in plan.md, Abschnitt 11)

## 1. Problem

Viele Privatpersonen im Kanton Bern füllen ihre Steuererklärung selbst aus und lassen dabei Abzüge liegen, weil sie nicht wissen, dass es sie gibt, oder weil die Bedingungen in der Wegleitung schwer zu finden sind. Typische Beispiele: Fahrkosten mit dem Velo, Weiterbildungskosten, Kinderdrittbetreuung, Spenden, Krankheitskosten über der Selbstbehaltsgrenze, Einkäufe in die Pensionskasse oder Nachzahlungen in die Säule 3a. Für Selbständige kommen Fragen zur Vorsorge und zum Geschäftsaufwand dazu. Die offizielle Wegleitung ist vollständig, aber nach Formularziffern aufgebaut, nicht nach der Lebenssituation einer Person.

## 2. Ziel

Eine Web-App, die mit einfachen Fragen die Lebenssituation erfasst (ohne Beträge im Median in unter fünf Minuten) und danach eine persönliche Liste der möglichen Abzüge zeigt:

- für die Kantons- und Gemeindesteuern Kanton Bern und für die direkte Bundessteuer, nebeneinander,
- mit Bedingungen, Maximalbeträgen bzw. Berechnungsweise, benötigten Belegen, dem Ort in der Steuererklärung und der Ziffer in der Veranlagungsverfügung,
- optional mit dem abziehbaren Betrag, wenn die Person ihre eigenen Beträge eingibt,
- mit Quellenangabe für jeden Abzug.

Version 1 ist eine kostenlose, öffentliche Demo für die Steuerjahre 2026 und 2027; das Steuerjahr 2026 hat Vorrang. Die Daten der Nutzerinnen bleiben im Browser.

## 3. Zielgruppe

- Natürliche Personen im Kanton Bern, die für das Steuerjahr 2026 oder 2027 eine ordentliche Steuererklärung ausfüllen (z. B. mit TaxMe-Online) oder das Steuerjahr 2027 planen:
  - unselbständig oder selbständig erwerbend (auch beides), nicht erwerbstätig oder im Ruhestand,
  - alle Zivilstände: ledig, verheiratet bzw. in eingetragener Partnerschaft, getrennt, geschieden, verwitwet,
  - mit oder ohne Kinder, auch unverheiratete Eltern und Eltern mit geteilter Obhut,
  - auch Quellenbesteuerte, die eine ordentliche Steuererklärung einreichen (nachträgliche ordentliche Veranlagung).
- Persona 1: Nina, 27, ledig, Pflegefachfrau in Thun mit Schichtdienst, pendelt mit dem Zug nach Bern, macht eine Weiterbildung und zahlt in die Säule 3a ein.
- Persona 2: Marco und Lea, 38 und 36, verheiratet, beide berufstätig, zwei Kinder in der Kita, wohnen in Köniz, haben eine Hypothek und spenden regelmässig.
- Persona 3: Sara, 45, ledig, selbständige Physiotherapeutin mit eigener Praxis in Burgdorf, ohne Pensionskasse, zahlt in die Säule 3a ein und fährt mit dem eigenen Auto zu Hausbesuchen.
- Persona 4: Luca, 34, Elektroinstallateur in Langenthal, nicht verheiratet und getrennt von der Mutter seines Sohnes (5), gemeinsame elterliche Sorge, alternierende Obhut, zahlt Unterhaltsbeiträge und einen Teil der Kita-Kosten.
- Referenzfall «ohne Spezialfälle» (für AK-2.4): ledig, angestellt mit Pensionskasse, Arbeitsweg mit dem öffentlichen Verkehr, keine Kinder, keine weiteren Themen.
- Nicht Zielgruppe von Version 1 (TaxBear zeigt einen Hinweis und endet): Personen ohne Wohnsitz im Kanton Bern, unterjährige Steuerpflicht (Zuzug aus dem oder Wegzug ins Ausland, Todesfall), Quellenbesteuerte ohne ordentliche Steuererklärung, juristische Personen (spätere Spec für Unternehmen).

## 4. User Stories und Akzeptanzkriterien

### US-1 Einstieg
- AK-1.1: Die Startseite erklärt in drei Sätzen, was TaxBear macht, für wen es gedacht ist und dass es keine Steuerberatung ist.
- AK-1.2: Sie zeigt, für welche Steuerjahre die Angaben gelten («Steuerjahr 2026, Steuererklärung 2027» und «Steuerjahr 2027, Steuererklärung 2028»), und je Steuerjahr den Stand der Daten: das jüngste Verifizierungsdatum im veröffentlichten Katalog. Angeboten wird nur ein Steuerjahr, dessen Katalog veröffentlicht ist.
- AK-1.3: Ein Hinweis erklärt, dass Antworten den Browser nicht verlassen.

### US-2 Fragebogen
- AK-2.1: Der Fragebogen ist adaptiv: Fragen erscheinen nur, wenn sie für die bisherigen Antworten relevant sind (z. B. Fragen zur Kinderbetreuung nur mit Kindern, Fragen zur Vorsorge Selbständiger nur für Selbständige). Fragen, die pro Person oder pro Kind gelten, werden für jede Person bzw. jedes Kind gestellt.
- AK-2.2: Pro Bildschirm (Fragekarte) eine Frage oder eine kleine Gruppe zusammengehöriger Fragen, mit Fortschrittsanzeige, Zurück-Funktion und Hilfetext («Warum fragen wir das?»). Wo eine Antwort Fachwissen voraussetzt, gibt es die Antwort «Weiss nicht».
- AK-2.3: Beträge sind immer optional. Ohne Beträge zeigt die Auswertung Bedingungen und Maximalbeträge bzw. die Berechnungsweise. Mit Beträgen zeigt sie zusätzlich den abziehbaren Betrag für Kanton und Bund, auch bei Abzügen, die vom Einkommen abhängen (z. B. Krankheitskosten, Vergabungen, Zweiverdienerabzug, Abzug für kleine bis mittlere Einkommen). Dafür fragt TaxBear optional nach Einkommenszahlen wie Nettolohn oder Reineinkommen.
- AK-2.4: Ohne Beträge kommt der Referenzfall mit höchstens 12 Fragekarten durch, jede Persona mit höchstens 25. Jede Fragekarte zählt, auch Wiederholungen pro Person oder Kind; optionale Betragsfelder auf derselben Karte zählen nicht.
- AK-2.5: Antworten lassen sich jederzeit ändern; die Auswertung aktualisiert sich entsprechend.
- AK-2.6: Während der Sitzung hält TaxBear die Antworten im sessionStorage des Browser-Tabs, sodass ein Reload sie nicht löscht; beim Schliessen des Tabs verschwinden sie. Auf ausdrücklichen Wunsch speichert TaxBear den Fortschritt dauerhaft im localStorage. «Daten löschen» entfernt beides.
- AK-2.7: Der Fragebogen klärt zuerst, ob TaxBear passt (Wohnsitz im Kanton Bern, ganzjährige Steuerpflicht, ordentliche Steuererklärung), und die Erwerbssituation jeder steuerpflichtigen Person (unselbständig, selbständig, beides, nicht erwerbstätig, im Ruhestand). Passt TaxBear nicht, zeigt er einen Hinweis mit Link auf die offizielle Information und endet.
- AK-2.8: Werden mehrere Steuerjahre angeboten, wählt die Person zu Beginn des Fragebogens das Steuerjahr; sie kann es später ändern. Der Browser lädt immer die Kataloge aller angebotenen Steuerjahre, damit kein Request die Wahl verrät.

### US-3 Auswertung
- AK-3.1: Die Auswertung gruppiert die Abzüge in:
  1. «Wahrscheinlich möglich»: Abzüge, deren Bedingungen nach den Antworten erfüllt sind und die man selbst geltend machen muss, auch indem man die nötigen Angaben in der Steuererklärung macht (z. B. Kinder angeben).
  2. «Bitte prüfen»: Abzüge, deren Bedingungen teilweise erfüllt oder unklar sind (Antwort «Weiss nicht» oder fehlende Angabe), mit der offenen Frage.
  3. «Erhältst du automatisch»: Abzüge, die die Steuerverwaltung laut Quelle selbst gewährt (z. B. allgemeiner Abzug), zur Information.
  4. «Tipp fürs nächste Jahr»: Handlungsmöglichkeiten, die erst für ein späteres Steuerjahr wirken (z. B. Säule 3a einzahlen). Ein Tipp kann zusätzlich zu einem Abzug in einer anderen Gruppe erscheinen.

  Status und Beträge gelten je Steuerhoheit und, wo der Abzug so gilt, je Person, je Kind oder je unterstützte Person.
- AK-3.2: Jeder Abzug zeigt: Titel, kurze Erklärung, Bedingungen, Maximalbetrag oder Berechnungsweise für Kanton und Bund, falls Beträge eingegeben wurden den abziehbaren Betrag für Kanton und Bund, benötigte Belege, den Ort in der Steuererklärung des Kantons Bern und die Ziffer in der Veranlagungsverfügung (beide getrennt beschriftet, soweit die Quellen sie nennen) und einen Link zur offiziellen Quelle. Abzüge beim Vermögen (Kanton) stehen beim betreffenden Abzug. Stammt der Ort in der Steuererklärung aus der Wegleitung des Vorjahrs, weil die Wegleitung des Steuerjahrs noch fehlt, steht dabei «gemäss Wegleitung <Vorjahr>». Hat TaxMe-Online eine Stelle für den Abzug, nennt er auch den Ort in TaxMe-Online, getrennt beschriftet. Stammt dieser aus TaxMe-Online des Vorjahrs, weil TaxMe-Online für das Steuerjahr noch fehlt, steht dabei «gemäss TaxMe-Online <Vorjahr>». Fehlt der Ort in TaxMe-Online, zeigt TaxBear den Abzug trotzdem.
- AK-3.3: Unterscheiden sich Kanton und Bund (Betrag, Berechnung oder Bedingungen, oder es gibt den Abzug nur bei einer Steuerhoheit), zeigt die Ergebniskarte beide nebeneinander mit dem Vermerk «Kanton und Bund unterschiedlich».
- AK-3.4: Die Auswertung nennt das gewählte Steuerjahr und enthält den Hinweis, dass sie keine Steuerberatung ist und die Steuerverwaltung abschliessend entscheidet.
- AK-3.5: Für Selbständige zeigt die Auswertung eine Checkliste typischer Posten des Geschäftsaufwands mit Bedingungen, Belegen und Quellen, aber ohne Beträge. Ausgenommen sind vier Werte, die bestimmen, ob eine Regel gilt: Stichtag des ersten Geschäftsabschlusses, Umsatzgrenze der vereinfachten Buchhaltung, Aufbewahrungsfrist und Anzahl Jahre des Verlustvortrags. Sie erscheinen als verifizierte Parameter mit Quelle (Entscheidungsprotokoll vom 2026-12-11).

### US-4 Export
- AK-4.1: Die Auswertung lässt sich als druckfreundliche Checkliste anzeigen und über den Browser als PDF speichern.
- AK-4.2: Die Checkliste nennt das Steuerjahr und enthält pro Abzug Titel, Ziffern, Belege zum Abhaken und die Quelle, aber keine Angaben zur Person ausser den eingegebenen Beträgen.

### US-5 Feedback
- AK-5.1: Zu jedem Abzug gibt es «Fehler melden» und auf der Auswertung «Abzug fehlt». Gespeichert werden nur Text (höchstens 1'000 Zeichen), Art der Meldung, betroffene Regel, Steuerjahr und Zeitpunkt. Das Formular bittet, keine persönlichen Angaben einzutragen.
- AK-5.2: Sandro liest Feedback per CLI im Container aus und markiert es dort als erledigt. Es gibt keinen Admin-Bereich.

### US-6 Katalog und Aktualität
- AK-6.1: Jeder angezeigte Betrag stammt aus einem Parameter oder ist aus Parametern und eigenen Eingaben berechnet. Jeder Parameter hat Quelle, Fundstelle, Abrufdatum, Prüfsumme der archivierten Quelle und Verifizierungsvermerk.
- AK-6.2: Ein Abzug erscheint in der öffentlichen App nur, wenn seine Angaben (Bedingungen, Texte, Belege, Ziffern, Quellen) und alle seine Parameter für Kanton und Bund verifiziert sind. Ist nur ein Teil verifiziert, fehlt der ganze Abzug.
- AK-6.3: Ein Steuerjahr lässt sich ergänzen, ohne C#-Code zu ändern, solange sich nur Beträge ändern. Ein Test mit einem erfundenen Folgejahr belegt das.
- AK-6.4: Eine Verifizierung verfällt, sobald sich Wert, Quelle oder Fundstelle ändern; `catalog validate` meldet das als Fehler.
- AK-6.5: Ein Katalog nutzt nur Quellen, die für sein Steuerjahr gelten. Werte des Vorjahrs sind nie Platzhalter: Fehlt eine Quelle, bleibt der Wert leer und der Abzug in diesem Steuerjahr ausgeblendet. Einzige Ausnahmen sind der Ort in der Steuererklärung und der Ort in TaxMe-Online, je mit dem Vermerk aus AK-3.2.

### US-7 Rechtliches und Vertrauen
- AK-7.1: Seiten «Impressum», «Datenschutz» und «So funktioniert TaxBear» (Methodik, Quellen, Grenzen) sind von jeder Seite erreichbar.
- AK-7.2: Die App nutzt keine Cookies ausser technisch notwendigen und lädt keine Ressourcen von Drittanbietern.

### US-8 Betrieb der Demo
- AK-8.1: Die Demo läuft als Docker-Stack auf einem Server mit TLS (Caddy). Security-Header und Rate-Limiting für API und Feedback setzt die App selbst.
- AK-8.2: Die Datenbank wird täglich gesichert; eine Wiederherstellung ist dokumentiert und einmal getestet.
- AK-8.3: Anonyme Nutzungszahlen (Anzahl gestarteter und abgeschlossener Fragebogen pro Tag) sind ohne Personenbezug verfügbar.

## 5. Umfang der Abzüge

Grundlage sind die Übersicht «Abzüge 2026 auf einen Blick» der Steuerverwaltung des Kantons Bern, die Wegleitung natürliche Personen, die Unterlagen der ESTV zur direkten Bundessteuer und für Selbständige die entsprechenden Merkblätter. Version 1 umfasst:

**Selbst geltend zu machen**
- Säule 3a (mit und ohne Pensionskasse), inkl. der ab 2026 möglichen Nachzahlungen für Beitragslücken
- Einkäufe in die Pensionskasse (2. Säule)
- Fahrkosten Arbeitsweg (öffentlicher Verkehr; Velo, E-Bike, Motorfahrrad und Motorrad mit gelbem Kontrollschild; Auto; Motorrad mit weissem Kontrollschild)
- Auswärtige Verpflegung, Mehrkosten bei Schicht- und Nachtarbeit
- Wochenaufenthalt: Verpflegung, Unterkunft und Heimfahrten
- Übrige Berufskosten (Pauschale) und Berufskosten Nebenerwerb
- Berufsorientierte Aus- und Weiterbildungskosten
- Kinderabzug (Einkommen; beim Kanton auch Vermögen)
- Kinderdrittbetreuungskosten
- Abzug für auswärtige Ausbildung der Kinder (Kanton)
- Abzug für Alleinstehende mit eigenem Haushalt (Kanton)
- Versicherungsprämien und Sparzinsen (Versicherungsabzug)
- Selbst getragene Krankheits- und Unfallkosten (über dem Selbstbehalt)
- Behinderungsbedingte Kosten
- Vergabungen (Spenden an gemeinnützige Organisationen)
- Mitgliederbeiträge und Zuwendungen an politische Parteien
- Unterstützungsabzug
- Unterhaltsbeiträge (Alimente) an getrennte oder geschiedene Ehegatten und für minderjährige Kinder, auch bei unverheirateten Eltern und geteilter Obhut
- Private Schuldzinsen
- Für Nichterwerbstätige und Rentner: eigene Abzüge, soweit die Quellen welche vorsehen (z. B. Beiträge an die AHV)
- Für Selbständige: Säule 3a ohne Pensionskasse, freiwillige berufliche Vorsorge und Einkauf, Sozialversicherungsbeiträge; Geschäftsaufwand als Checkliste ohne Beträge

**Automatisch gewährt (zur Information; mit Berechnung, wenn Einkommenszahlen eingegeben sind)**
- Allgemeiner Abzug (Kanton; ab 2027 für Alleinstehende auch beim Vermögen), Abzug für Verheiratete (Einkommen; beim Kanton auch Vermögen), Zweiverdienerabzug, Abzug für kleine bis mittlere Einkommen (Kanton)

Die Einordnung «automatisch» folgt der Quelle (Fussnote 2 in «Abzüge 2026 auf einen Blick» bzw. «Abzüge 2027 auf einen Blick»). Für Abzüge, die nicht in dieser Übersicht stehen, bestätigt Phase 1 Bestand, Bedingungen und Steuerhoheit aus den Quellen. Die vollständige Liste mit Ziffern steht in plan.md, Abschnitt 4. Massgebend sind die offiziellen Quellen; Abweichungen werden dort korrigiert, nicht hier.

**Steuerjahr 2027:** derselbe Umfang, nach den Quellen, die für 2027 gelten. Neu ist beim Kanton ein Abzug vom Vermögen für Alleinstehende; «Abzüge 2027 auf einen Blick» führt ihn beim allgemeinen Abzug, TaxBear ebenso. Was sich gegenüber 2026 ändert, steht in plan.md, Abschnitt 4b.

## 6. Qualitätsziele

| Ziel | Messung |
|---|---|
| Fachliche Korrektheit | Alle Fallbeispiele (je Steuerjahr mind. 30, aus den Quellen hergeleitet und von Sandro geprüft; wer herleitet, regelt plan.md, Abschnitt 4) liefern genau die erwarteten Abzüge und Beträge. Jede Regel ist je Steuerjahr und Steuerhoheit mindestens einmal erfüllt und einmal nicht erfüllt abgedeckt (automatisch geprüft) |
| Nachvollziehbarkeit | 100 % der angezeigten Beträge haben Quelle und gültigen Verifizierungsvermerk (automatisch geprüft) |
| Dauer | Ohne Beträge Median unter 5 Minuten im Usability-Test mit mindestens 3 Personen |
| Barrierefreiheit | Keine Befunde mit Schweregrad «critical» oder «serious» in der automatischen axe-Prüfung aller Seiten; Bedienung nur mit Tastatur möglich |
| Performance | Startseite: Largest Contentful Paint unter 2 s (Lighthouse, Mobilprofil). Fragebogen: bei leerem Cache in unter 5 s bedienbar, gemessen mit Playwright bei 10 Mbit/s, 100 ms Latenz und vierfach gedrosselter CPU |
| Datenschutz | Kein Request an den Server enthält Antworten, keine SignalR-Verbindung, nur Requests an den eigenen Origin (automatisierter E2E-Test mit eindeutigen Testwerten) |

## 7. Nicht-Ziele (Version 1)

- Keine Berechnung der Steuerschuld oder der Steuerersparnis in Franken.
- Kein Ausfüllen oder Einreichen der Steuererklärung, kein Import aus TaxMe, kein Upload von Belegen.
- Keine Benutzerkonten, keine Zahlungen, kein Premium-Modell.
- Keine juristischen Personen (spätere Spec für Unternehmen). Für Selbständige keine Buchhaltung: TaxBear berechnet weder Geschäftsergebnis noch Geschäftsaufwand, Abschreibungen oder Privatanteile.
- Keine Liegenschaftsabzüge (Unterhaltskosten, Eigenmietwert), nur Hinweis, dass es sie gibt und wo sie stehen.
- Keine unterjährige Steuerpflicht, keine Quellenbesteuerten ohne ordentliche Steuererklärung, keine Personen ohne Wohnsitz im Kanton Bern (jeweils Hinweis und Ende).
- Keine anderen Kantone und keine weiteren Steuerjahre als 2026 und 2027.
- Kein Französisch in Version 1 (Texte und Struktur sind aber dafür vorbereitet).
- Keine KI-Funktionen.

## 8. Offene Fragen

- Fachliche Prüfung: Kann eine Fachperson (Treuhänder/in) den Katalog vor dem Livegang einmal prüfen? Mit Selbständigen und allen Familienkonstellationen ist das wichtiger als zuvor. Falls ja, in Task 7.1b, bevor der Katalog 2026 veröffentlicht wird.
- Wegleitung 2026: am 2026-12-21 erschienen und mit Task 7.1 abgeglichen; der Katalog 2026 stützt sich seither auf sie statt auf die Wegleitung 2025 (Entscheidungsprotokoll vom 2026-12-21). Offen bleiben die Entscheide, die auf eine Auskunft der Steuerverwaltung warten (`abzuege.md`, «Fragen an Sandro»).
- Wegleitung 2027: Sie erscheint erst nach dem Steuerjahr. Bis dahin gilt für den Ort in der Steuererklärung die Wegleitung 2026 mit Vermerk (AK-3.2), danach folgt der Abgleich (Task 7.5).
- Ältere Steuerjahre: Wann fällt ein Steuerjahr aus dem Angebot, z. B. 2026, wenn 2028 dazukommt? Der Ablauf für ein neues Steuerjahr (README, «Neues Steuerjahr»; Task 7.3) regelt das nicht.
- Liegenschaftsabzüge als Erweiterung für Spec 001.1?
- Kosten der Verwaltung des Privatvermögens durch Dritte (StG Art. 37, DBG Art. 32 Abs. 1; Wegleitung 2a der ESTV, Ziffer 15): Die Quellen nennen sie, Abschnitt 5 nicht. Gehören sie in eine spätere Version (Entscheidungsprotokoll vom 2026-12-10)?
- Bezahlte Leibrenten und dauernde Lasten (StG Art. 38 Abs. 1 Bst. b, DBG Art. 33 Abs. 1 Bst. b; Formular 5, Ziffer 5.1): Die Quellen nennen sie neben den Unterhaltsbeiträgen, Abschnitt 5 nicht. Gehören sie in eine spätere Version (Entscheidungsprotokoll vom 2026-12-10)?
- Land- und Forstwirtschaft (Formular 10; Wegleitung 2026, ab S. 68): gehört nicht zu Version 1; TaxBear zeigt Landwirtinnen und Landwirten nur einen Hinweis auf die Wegleitung (Entscheidungsprotokoll vom 2026-12-11). Gehört sie in eine spätere Version?
- Tarife für Familien: Verheiratetentarif, Elterntarif und Steuerermässigung je Kind sind keine Abzüge, und TaxBear rechnet keine Steuer (Task 1.3; `abzuege.md`, Abschnitt I). Soll die Auswertung trotzdem darauf hinweisen, z. B. bei Alleinerziehenden?
- Unterjährige Steuerpflicht als Erweiterung?
- Tipp «Einkauf in die Pensionskasse»: Die Quellen 2026 beschreiben den Einkauf nur als Abzug im Jahr der Zahlung, nicht als Möglichkeit für ein späteres Jahr (Task 4.1b). Als «Tipp fürs nächste Jahr» aufnehmen, sobald eine Quelle ihn trägt?
- Gleiche Tipps bei Paaren: Auswertung und Checkliste zeigen einen Tipp je Person; bei Paaren steht derselbe Text zweimal, mit «Person 1:» und «Person 2:» (Tasks 4.1b und 4.2). Gleiche Tipps zusammenfassen, z. B. «Person 1 und Person 2: …»?
- Geschätzte Steuerersparnis (z. B. über einen Grenzsteuersatz) als spätere Funktion? Rechtlich und fachlich heikel.
- Französisch und weitere Kantone als eigene Specs?
- PWA: Soll die Web-App installierbar werden?
- Ladezeit: Die WASM-Dateien schon auf der Startseite vorladen, damit der Fragebogen nach dem Klick schneller bedienbar ist (Task 5.4)?
- Ladezeit des Fragebogens: In Version 1 lokal nach 5.2 bis 5.6 s bedienbar statt unter 5 s (Abschnitt 6). Die restliche Rechenzeit geht vor allem ins Laden von Typen und ins Aufbereiten von Methoden im Interpreter von .NET (plan.md, Abschnitt 1). Helfen könnten AOT, falls der grössere Download den Gewinn nicht aufhebt, oder eine schnellere künftige Runtime für WebAssembly. Bei einem Update von .NET neu messen?
- Themenwahl: Die Themen erscheinen seit Task 3.2 als Kästchen, ihre Texte in questions.yaml sind aber Fragen, z. B. «Beiträge an die Säule 3a im Jahr 2026 einbezahlt?». Als Aussagen ohne Fragezeichen formulieren (Task 5.4)?
- Meldungen löschen: Wer in einer Meldung persönliche Angaben einträgt, kann ihre Löschung verlangen. Ein CLI-Befehl `feedback delete <id>`? Bis dahin löscht der Betreiber per SQL in `db` (README; Task 5.2).
- Premium für Unternehmen (spätere Spec): Benutzerkonten, Zahlungen, juristische Personen. Welche Annahmen muss Version 1 schon treffen, damit das später ohne Umbau geht? (siehe plan.md, Abschnitt 9)
- Lizenz: Das Repo ist vorerst öffentlich unter MIT. Bei einem Premium-Angebot prüfen, ob das so bleibt (Code im Browser ist ohnehin einsehbar).
