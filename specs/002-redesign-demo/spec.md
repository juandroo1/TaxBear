# Spec 002 – TaxBear: Redesign, Dark Mode und Demo

Status: Umgesetzt · Version 0.2 (Version 0.1 von Sandro freigegeben am 2026-12-17, die Erweiterung um US-4 am 2026-12-20; umgesetzt am 2026-12-22)

## 1. Problem

- Die Oberfläche aus Spec 001 funktioniert und erfüllt die Ziele zur Barrierefreiheit, wirkt aber schlicht und wenig zeitgemäss. Sie zeigt auf jedem Bildschirm eine einzige Spalte von höchstens 42rem (rund 670 px) und passt bei grösserer Breite fast nur die Schrift eines Titels an. Auf Tablet und Desktop bleibt der grösste Teil der Fläche leer, und die Auswertung mit vielen Karten wird lang.
- Der Dark Mode folgt nur der Einstellung des Geräts (Plan 001, Abschnitt 7). Wer TaxBear anders sehen will als das Gerät, kann nicht umschalten.
- Auf dem Server (taxbear.duckdns.org) lässt sich TaxBear nicht ausprobieren. Er bietet nur veröffentlichte Kataloge mit verifizierten Angaben an (Spec 001, AK-1.2 und AK-6.2). Der Katalog 2026 bleibt ein Entwurf, bis die Wegleitung 2026 als PDF erscheint und Sandro ihn verifiziert hat (Tasks 001/7.1 und 001/7.1b). Erfasst sind aber schon 31 Einträge und 184 Parameter mit Quellen.
- Nach dem Redesign (Version 0.1) zeigt sich im Fragebogen (Sandro, 2026-12-20):
  - Während er lädt, stehen einige Sekunden lang graue Balken in der Form der Fragekarte da. Das wirkt seltsam.
  - Eine Fragekarte zeigt oft mehrere Fragen untereinander, im Referenzfall auf «Erwerb und Pensionskasse» acht. Auf dem Smartphone wird sie lang.
  - Zur Auswertung kommt man erst, wenn alle Karten beantwortet sind.
  - «Weiter» steht unten links; natürlicher ist unten rechts, vor allem auf dem Smartphone.

## 2. Ziel

1. Ein Redesign, das modern, ruhig und vertrauenswürdig wirkt und sich jeder Bildschirmgrösse anpasst, vom Smartphone bis zum breiten Desktop. Inhalte und Funktionen bleiben dieselben.
2. Ein Umschalter für die Darstellung: «System», «Hell» und «Dunkel».
3. Ein Demo-Modus: Der Server zeigt den Katalog 2026 mit den Quellen von heute, obwohl Sandro ihn noch nicht verifiziert hat. Die Demo ist öffentlich, und jede Seite kennzeichnet sie deutlich. Bis der Katalog 2026 veröffentlicht ist, läuft der Server als Demo, nicht als Produktion.
4. Ein Fragebogen, der Frage für Frage führt (US-4, ab Version 0.2): eine Frage je Schritt, «Weiter» unten rechts und nach jeder Frage der Weg zur Auswertung; während er lädt, Beary statt grauer Balken.

## 3. Verhältnis zu Spec 001

- Spec 001 gilt weiter: Zielgruppe, Inhalte, Regeln, Katalog, Datenschutz, Sicherheit und fachliche Korrektheit. Spec 002 ändert nur die Darstellung, das Farbschema, den Betrieb des Servers und mit US-4, wie der Fragebogen die Fragen zeigt.
- Spec 001 ruht, bis die Wegleitung 2026 als PDF erscheint. Dann hat Task 001/7.1 Vorrang, und Spec 002 geht danach weiter.
- Abweichungen von Spec 001, nur im Demo-Modus:
  - AK-1.2: Angeboten wird auch ein Steuerjahr, dessen Katalog ein Entwurf ist.
  - AK-6.2: Ein Abzug erscheint auch, wenn Angaben oder Parameter nicht verifiziert sind, gekennzeichnet nach AK-1.2 dieser Spec.
- Weitere Abweichung: Der Dark Mode bekommt einen Umschalter (Plan 001, Abschnitt 7: «ohne Schalter»).
- Abweichungen durch US-4, auch ohne Demo-Modus:
  - AK-2.2: Jeder Schritt zeigt genau eine Frage statt «eine Frage oder eine kleine Gruppe zusammengehöriger Fragen». Die Fragekarten bleiben als Abschnitte mit ihrem Titel.
  - US-3: Die Auswertung gibt es auch, bevor alle Fragen beantwortet sind (AK-4.4). Offene Fragen sind dort eine fehlende Angabe nach AK-3.1, Gruppe «Bitte prüfen».
  - AK-2.4 zählt weiter die Fragekarten, also die Abschnitte. Die Zahl der Schritte nennt Plan 002, Abschnitt 8.
- Ohne Demo-Modus verhält sich TaxBear wie in Spec 001 beschrieben, mit den Abweichungen durch US-4.
- Schreibweise: «Task 1.1» meint in diesem Ordner einen Task von Spec 002, «Task 001/7.1» einen Task von Spec 001. Ebenso meint «AK-1.2» ein Akzeptanzkriterium dieser Spec, «Spec 001, AK-1.2» eines von Spec 001.

## 4. User Stories und Akzeptanzkriterien

### US-1 Demo auf dem Server

- AK-1.1: Im Demo-Modus lässt sich auf dem Server der Fragebogen für das Steuerjahr 2026 von Anfang bis zur Auswertung und zur Checkliste durchlaufen, mit allen Einträgen des Katalogs, auch den nicht verifizierten. Fehlt einem Parameter der Wert (heute 8, die erst die Wegleitung 2026 liefert), steht «[Wert fehlt]» wie heute im Entwicklungsmodus.
- AK-1.2: Im Demo-Modus zeigt jede Seite oben gut sichtbar: «Demo: Die Angaben sind noch nicht geprüft und können Fehler enthalten.» Jede Ergebnis- und Tippkarte trägt den Vermerk «Nicht geprüft», und die Checkliste nennt den Hinweis auch gedruckt.
- AK-1.3: TaxBear bietet kein Steuerjahr an, dessen Katalog keine Fragekarten hat, auch nicht im Demo- oder Entwicklungsmodus. Der heute leere Entwurf 2027 erscheint erst, wenn Task 001/1.11 ihn füllt.
- AK-1.4: Suchmaschinen sollen die Demo nicht aufnehmen: Jede Antwort im Demo-Modus trägt `X-Robots-Tag: noindex, nofollow`.
- AK-1.5: Ohne Demo-Modus gilt Spec 001 unverändert. Sandro schaltet den Demo-Modus aus, wenn er den Katalog 2026 veröffentlicht (Task 001/7.1b).
- AK-1.6: Der Datenschutz bleibt wie in Spec 001 (Abschnitt 6, «Datenschutz»), auch im Demo-Modus: keine Antworten an den Server, keine weiteren Cookies, nur Requests an den eigenen Origin.

### US-2 Darstellung hell und dunkel

- AK-2.1: Die Kopfzeile jeder Seite bietet die Wahl der Darstellung: «System» (wie das Gerät), «Hell» und «Dunkel». Ohne Wahl gilt «System».
- AK-2.2: Die Wahl wirkt sofort, ohne Neuladen und ohne Request. Sie gilt auf allen Seiten, im Fragebogen, nach einem Reload und in neuen Tabs desselben Browsers.
- AK-2.3: TaxBear speichert die Wahl im localStorage des Browsers, ohne Cookie; «System» entfernt den Eintrag. «Daten löschen» im Fragebogen betrifft nur die Antworten, nicht die Darstellung.
- AK-2.4: Die Seiten erscheinen beim Laden gleich in der gewählten Darstellung, ohne kurz in der anderen aufzublitzen.
- AK-2.5: Der Umschalter ist mit Tastatur und Screenreader bedienbar und nennt die aktuelle Wahl. Ohne JavaScript fehlt er, und die Seiten folgen dem Gerät.
- AK-2.6: Hell und dunkel erfüllen die Kontraste nach WCAG 2.1 AA: Texte mindestens 4.5:1, Bedienelemente, Rahmen und Fokus mindestens 3:1. Gedruckt wird immer hell.
- AK-2.7: Die Datenschutzerklärung nennt den Eintrag im localStorage, seinen Zweck und wie man ihn entfernt.

### US-3 Redesign

- AK-3.1: Das neue Erscheinungsbild folgt einem Entwurf, den Sandro freigibt (Task 2.1): Farben, Schrift, Abstände, Formen, Symbole, Layout je Bildschirmbreite und alle Komponenten aus Plan 001, Abschnitt 7, je hell und dunkel. Es bleibt eigenständig und erinnert weder an die Steuerverwaltung noch an TaxMe (CLAUDE.md, «Leitplanken»). Beary bleibt und ist in beiden Darstellungen gut sichtbar.
- AK-3.2: Das Layout passt sich von 320 px Breite bis zum breiten Desktop an. Auf dem Smartphone steht alles in einer Spalte. Auf Tablet und Desktop nutzt TaxBear die Breite, wo es dem Lesen und Bedienen hilft, z. B. mit Kanton und Bund nebeneinander oder einer zweiten Spalte. Lesetext bleibt höchstens rund 75 Zeichen breit.
- AK-3.3: Die Auswertung beginnt mit einer Übersicht ihrer Gruppen («Wahrscheinlich möglich», «Bitte prüfen», «Erhältst du automatisch», «Tipp fürs nächste Jahr») mit der Anzahl Einträge je Gruppe. Ein Klick führt zur Gruppe, ohne die Adresse der Seite zu ändern.
- AK-3.4: Bei 320 px Breite und bei 400 % Zoom scrollt keine Seite waagrecht (WCAG 1.4.10). Text lässt sich auf 200 % vergrössern, ohne dass Inhalt verloren geht (WCAG 1.4.4).
- AK-3.5: Knöpfe, Auswahlfelder, Umschalter und Links in Navigationen sind mindestens 44 × 44 px gross oder haben so viel Abstand zueinander (WCAG 2.5.5 als Ziel, mindestens WCAG 2.2, 2.5.8).
- AK-3.6: Während der Fragebogen lädt, zeigt TaxBear eine ruhige Ladeanzeige in der Form der Fragekarte statt einer leeren Fläche mit Text. Übergänge dauern höchstens 200 ms. Stellt das Gerät «Bewegung reduzieren» ein (`prefers-reduced-motion`), bewegt sich nichts.
- AK-3.7: Inhalte, Texte mit steuerlichem Inhalt, Reihenfolge der Fragen, Fokusführung und Funktionen bleiben wie in Spec 001, und deren Akzeptanzkriterien gelten weiter. Ausgenommen ist, was US-4 ändert: Schritte, Fokus und der Weg zur Auswertung. Texte der Bedienung darf der Entwurf ändern; Sandro gibt sie mit dem Entwurf frei.
- AK-3.8: Die Checkliste druckt hell, ohne Kopfzeile, Fussleiste, Umschalter und Beary. Sie nennt den Hinweis, dass TaxBear keine Steuerberatung ist, und im Demo-Modus den Hinweis aus AK-1.2.

### US-4 Fragebogen Schritt für Schritt

Ab Version 0.2. Das Erscheinungsbild folgt wie in AK-3.1 einem Entwurf, den Sandro freigibt (Task 4.1).

- AK-4.1: Während der Fragebogen lädt, zeigt TaxBear in der Fläche der Fragekarte Beary gross auf seiner runden Fläche, darunter den Text «Der Fragebogen wird geladen …». Die grauen Balken entfallen; das ersetzt in AK-3.6 «in der Form der Fragekarte». Beary ist dekorativ, der Text eine Statusmeldung für Screenreader. Solange der Fragebogen lädt, bewegt sich Beary langsam und ruhig; stellt das Gerät «Bewegung reduzieren» ein, steht er still.
- AK-4.2: Jeder Schritt zeigt genau eine Frage mit ihrer Hilfe und ihren Antworten.
  - Über der Frage steht der Titel ihrer Fragekarte als Abschnitt, z. B. «Haushalt» oder, bei zwei Personen, «Person 1: Erwerb und Pensionskasse».
  - Eine Themenwahl («Was trifft 2026 zu?») ist eine Frage: Alle Themen stehen als Kästchen in einem Schritt, die Folgefragen der angekreuzten Themen folgen als eigene Schritte.
  - Auch jeder Betrag ist ein eigener Schritt.
  - Reihenfolge, Texte, Bedingungen, Hilfen, «Weiss nicht» und die Prüfung der Antworten bleiben wie in Spec 001; «Weiter» prüft nur die Frage des Schritts.
  - Nach jedem Schritt liegt der Fokus auf der neuen Frage, damit Screenreader sie vorlesen.
- AK-4.3: Der Fortschritt nennt den Abschnitt und die Frage darin, z. B. «Haushalt, Frage 2 von 4»; der Balken zeigt den Stand im ganzen Fragebogen. Wie heute bei den Karten können Antworten Fragen dazubringen oder wegnehmen; dann ändern sich die Zahlen.
- AK-4.4: Sobald die Abschnitte vor den Fragen je Person beantwortet sind (heute «Steuerpflicht» und «Haushalt»), steht in jedem Schritt «Zur Auswertung». Der Knopf prüft die Frage des Schritts wie «Weiter» und zeigt dann die Auswertung mit den bisherigen Antworten.
  - Fragen, die noch offen sind, gelten dort wie «Weiss nicht»: Abzüge, die von ihnen abhängen, stehen unter «Bitte prüfen» und nennen die Frage mit «Noch nicht beantwortet: …». Offene Beträge bleiben leer wie in Spec 001, AK-2.3.
  - Oben in der Auswertung und in der Checkliste steht, dass noch Fragen offen sind. «Fragebogen fortsetzen» führt zur ersten offenen Frage. Die gespeicherten Antworten ändern sich dadurch nicht.
  - Keine Aussage widerspricht der Auswertung mit allen Antworten: Was hier «Wahrscheinlich möglich» oder «Erhältst du automatisch» ist, ist es mit allen Antworten auch; ein Abzug, der mit allen Antworten erscheint, erscheint hier mindestens unter «Bitte prüfen». Ein Test prüft das mit allen Fallbeispielen an jeder Stelle, an der «Zur Auswertung» möglich ist.
- AK-4.5: In jedem Schritt mit «Weiter», also auf der Karte zum Steuerjahr und bei jeder Frage, steht «Weiter» unten rechts, auf jeder Breite. «Zurück» steht links davon, «Zur Auswertung» wie im Entwurf. Die Tabulatortaste folgt der Reihenfolge der Anzeige, und die Eingabetaste in einem Feld löst weiter «Weiter» aus.
- AK-4.6: Ein gespeicherter Fortschritt aus der Zeit vor US-4, im sessionStorage oder im localStorage, bleibt gültig. Der Fragebogen öffnet ihn bei der ersten offenen Frage der gespeicherten Karte, ohne Antworten zu verlieren.

## 5. Qualitätsziele

| Ziel | Messung |
|---|---|
| Barrierefreiheit | Keine Befunde «critical» oder «serious» in der axe-Prüfung aller Seiten und Zustände, je hell und dunkel auf 390, 768 und 1280 px; Bedienung nur mit Tastatur möglich; Kontraste beider Darstellungen automatisch geprüft (AK-2.6) |
| Performance | Startseite: Largest Contentful Paint unter 2 s (Lighthouse, Mobilprofil) wie in Spec 001. Fragebogen: bei leerem Cache nicht langsamer bedienbar als vor dem Redesign, lokal im Wechsel mit dem Stand vor Task 2.2 gemessen (A B A B, je 5 Durchläufe) |
| Datenschutz | Der Datenschutztest aus Spec 001 läuft im Demo-Modus grün |
| Prüfbarkeit | Die CI legt zu jedem Lauf Bildschirmfotos aller Seiten und Zustände ab, auf 390, 768 und 1280 px, hell und dunkel, damit Sandro jede Änderung ohne lokalen Stack sieht |

## 6. Nicht-Ziele

- Keine Änderung an Regeln, Parametern, Quellen, Fragen, Abzugsangaben oder Fallbeispielen; der Katalog bleibt, wie er ist. US-4 ändert nur, wie der Fragebogen die Fragen des Katalogs zeigt.
- Die Demo verifiziert nichts: Sie ändert keinen Vermerk `verified` und keinen Status eines Katalogs.
- Keine Demo in Suchmaschinen (AK-1.4) und kein Zugang mit Passwort.
- Keine neuen Funktionen ausser dem Umschalter, dem Demo-Modus, der Übersicht der Gruppen in der Auswertung und dem Weg zur Auswertung nach jeder Frage (AK-4.4); keine PWA, kein Französisch, keine Konten.
- Keine Bibliotheken, Frameworks, Schriften oder Symbole von Dritten; kein CSS-Framework und keine Komponentenbibliothek (Plan, Abschnitt 1).

## 7. Offene Fragen

- Ende der Demo: Mit der Veröffentlichung des Katalogs 2026 (Task 001/7.1b) schaltet Sandro den Demo-Modus aus. Braucht es danach eine Demo für Entwürfe, z. B. für 2027, unter einer eigenen Adresse?
- Usability-Test (Task 001/6.4b): Läuft er auf der Demo statt auf Sandros Laptop? Dass er nach dem Redesign stattfindet, schlägt das Entscheidungsprotokoll vor.
- Bildschirmfotos im README (Task 001/7.2b) mit dem neuen Design, sobald der Katalog 2026 veröffentlicht ist.
- Ladezeitmessung ohne Neuanordnung durch Playwright: `LoadTimeTests` wartet mit `ToBeVisibleAsync` auf «Weiter». Dabei erzwingt Playwright während des Ladens eine Neuanordnung der Seite, die ein Browser ohne Playwright nicht macht. Ohne blockierendes Skript im `<head>` fällt sie in die Wartezeit auf das CSS, mit ihm in den Weg zu WebAssembly; das verzerrt Vergleiche leicht (Task 2.3, Aufzeichnung des Hauptthreads). Später prüfen, ob die Messung stattdessen auf die Marke wartet, die ihr Skript im Browser setzt. Das änderte alle Werte und bräuchte neue Vergleichsmessungen.
- Weiteres Redesign: Sandro plant später ein weiteres Redesign mit mehr Interaktion im Browser (JavaScript) und besserer Anpassung an die Bildschirmgrösse (2026-12-20). Was genau, klärt eine eigene Spec oder eine spätere Version dieser Spec; US-4 nimmt nichts davon vorweg.
- Länge des Fragebogens: Mit einer Frage je Schritt braucht der Referenzfall 35 statt 10 Schritte, Persona 2 67 statt 18 (Plan, Abschnitt 8). Ob das zu lang wirkt, zeigt der Usability-Test (Task 001/6.4b). Möglich wären danach z. B. ein Betrag im selben Schritt wie die Frage, zu der er gehört, oder eine Frage zu Beginn, ob man Beträge eingeben will.
- Beträge in der frühen Auswertung: Offene Beträge bleiben leer (AK-4.4). Wo ein Betrag die Bedingung entscheidet, zeigt die frühe Auswertung deshalb dasselbe wie ein leerer Betrag am Ende des Fragebogens: Der Abzug für kleine Einkommen ohne steuerbares Einkommen steht unter «Erhältst du automatisch», Versicherungsabzug, Krankheitskosten und Vergabungen stehen unter «Wahrscheinlich möglich», und die Behinderungskosten einer unterstützten Person fehlen. Mit den Beträgen der Fallbeispiele ändert sich das bei fünf Abzügen (Plan, Entscheidungsprotokoll vom 2026-12-21). Soll die frühe Auswertung solche Abzüge unter «Bitte prüfen» zeigen oder der Hinweis oben die Beträge nennen?
