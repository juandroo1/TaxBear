# Felder für Fallbeispiele

Hier stehen alle Felder des Antwortmodells, mit denen ein Fallbeispiel sein Profil beschreibt (plan.md, Abschnitt 3, «Antworten»). Aufbau eines Falls, Ablauf und Abdeckung: README im Hauptordner, Abschnitt «Fallbeispiele», und plan.md, Abschnitt 4.

## Lesehilfe

- **Teile:** Die Felder des Haushalts stehen direkt unter `profile`. Personen, Kinder und unterstützte Personen sind Listen (`persons`, `children`, `supported_persons`) mit je einem Eintrag pro Person. In Bedingungen und Fragen heisst ein Feld `<teil>.<feld>`, z. B. `person.net_wage` oder `child.birth_month`.
- **Antworten:** `unknown` heisst «weiss nicht», ein fehlendes Feld «nicht gefragt»; `null` ist ein Fehler. Berechnete Felder (Art «berechnet») stehen nie im Profil.
- **Pflichtantworten:** Zeigt der Fragebogen für das Profil eine Frage, die eine Antwort verlangt (Ja/Nein ausser Themen, Auswahl, Jahr, Anzahl), steht die Antwort im Profil, wo die Frage es erlaubt auch als `unknown`. Beträge und Zahlen sind freiwillig. Ein Test geht jeden Fall über die Bedienelemente des Fragebogens durch und vergleicht die Ergebnisse der Regeln (`tests/TaxBear.Web.Tests/Questionnaire/CaseDriveTests.cs`).
- **Zahlen:** Sie müssen in den Grenzen des Feldes liegen. Beträge sind in CHF und nie negativ, ausser beim Einkommen aus selbständiger Erwerbstätigkeit (Verlust). Die Einheit steht nur bei Feldern, die eine Bedingung mit einem Parameter derselben Einheit vergleichen kann.
- **Ja/Nein und Betrag:** Zu einer Situation gibt es ein Ja/Nein-Feld, z. B. `pillar_3a`. Der Betrag dazu heisst gleich mit `_amount`, z. B. `pillar_3a_amount`, und ist optional (AK-2.3).
- **Ausnahmen:** Felder für Ausnahmen heissen nach der Ausnahme, z. B. `meal_subsidy` oder `employer_pass`. So ergibt «nicht gefragt» den üblichen Fall.
- **Kinder oder unterstützte Personen:** Unter `children` stehen eigene Kinder, Stief- und Pflegekinder, auch volljährige; auch ein volljähriges Kind, bei dem ein Elternteil den Kinder- und der andere den Unterstützungsabzug hat. Unter `supported_persons` stehen alle anderen unterstützten Personen, z. B. Eltern oder ein volljähriges Kind ohne Ausbildung.
- **Gesundheit:** Die Felder von `health_needs` bis `nursing_home_disability` gibt es bei Person und Kind gleich; `health_needs` führt im Fragebogen zu den Fragen zur Gesundheit, die Regeln lesen es nicht. Die Krankheits- und Unfallkosten stehen beim Haushalt (`medical_costs`).

Die Liste unten entsteht aus dem Register `AnswerModel`. Ändert sich das Register, meldet `dotnet test`, dass sie veraltet ist, und legt die neue Fassung im Ausgabeordner ab.

## Felder

<!-- Feldliste: erzeugt aus dem Antwortmodell (AnswerModel), nicht von Hand ändern. -->

### Haushalt (`household`, 30 Felder)

| Feld | Art | Werte bzw. Einheit und Grenzen | Beschreibung |
|---|---|---|---|
| `resident_in_bern` | yes_no |  | Wohnsitz im Kanton Bern |
| `full_year_liability` | yes_no |  | Während des ganzen Steuerjahrs steuerpflichtig |
| `withholding_tax` | yes_no |  | Quellenbesteuert |
| `ordinary_tax_return` | yes_no |  | Reicht eine ordentliche Steuererklärung ein |
| `marital_status` | choice | `single`, `married`, `separated`, `divorced`, `widowed` | Zivilstand am Ende des Steuerjahrs; married gilt auch für die eingetragene Partnerschaft |
| `living_arrangement` | choice | `alone`, `concubinage`, `shared`, `with_spouse`, `separate_households` | Wohnsituation am Ende des Steuerjahrs: alone allein, allenfalls mit eigenen Kindern oder unterstützten Personen; concubinage im Konkubinat; shared mit weiteren Personen, die nicht unterstützt werden, z. B. in einer Wohngemeinschaft; with_spouse mit dem Ehegatten; separate_households Ehegatten mit je eigenem Haushalt |
| `partner_situation` | multi_choice | `employed`, `in_education`, `unemployed`, `unable_to_work`, `unable_to_care` | Im Konkubinat: Die Partnerin oder der Partner ist erwerbstätig, in Ausbildung, arbeitslos, erwerbsunfähig oder wegen der Erwerbsunfähigkeit auch betreuungsunfähig (unable_to_care); mehrere Werte möglich |
| `persons` | list | Einträge von `person`, 1 bis 2 | Steuerpflichtige Personen: eine, bei Ehepaaren zwei |
| `children` | list | Einträge von `child` | Eigene Kinder, Stief- und Pflegekinder, auch volljährige |
| `supported_persons` | list | Einträge von `supported_person` | Unterstützte Personen, die nicht unter den Kindern stehen, z. B. Eltern oder ein volljähriges Kind ohne Ausbildung |
| `net_income_be` | amount | `CHF`, ab 0 | Reineinkommen beim Kanton vor Abzug der Krankheits- und Unfallkosten und der Vergabungen |
| `net_income_ch` | amount | `CHF`, ab 0 | Reineinkommen beim Bund vor Abzug der Krankheits- und Unfallkosten und der Vergabungen |
| `taxable_income_be` | amount | `CHF`, ab 0 | Steuerbares Einkommen beim Kanton, ohne den Abzug für kleine bis mittlere Einkommen |
| `taxable_wealth_be` | amount | `CHF`, ab 0 | Steuerbares Vermögen beim Kanton |
| `investment_income_be` | amount | `CHF`, ab 0 | Steuerbare Vermögenserträge beim Kanton, z. B. aus Wertschriften, Eigenmietwert, Vermietung |
| `investment_income_ch` | amount | `CHF`, ab 0 | Steuerbare Vermögenserträge beim Bund; Erträge aus Beteiligungen mit Teilbesteuerung nur im steuerbaren Umfang |
| `insurance_premiums` | amount | `CHF`, ab 0 | Prämien im Steuerjahr für Krankenkasse sowie private Unfall- und Invalidenversicherung, vor Abzug der Prämienverbilligung |
| `premium_reduction` | yes_no |  | Prämienverbilligung erhalten |
| `premium_reduction_amount` | amount | `CHF`, ab 0 | Erhaltene Prämienverbilligung |
| `pillar_3b_premiums` | amount | `CHF`, ab 0 | Prämien und Beiträge im Steuerjahr für Lebens- und Rentenversicherungen der Säule 3b |
| `savings_interest` | amount | `CHF`, ab 0 | Zinsen aus Sparkapitalien: Bankkonten, Obligationen, Kassenscheine, private Darlehen |
| `medical_costs` | yes_no |  | Selbst getragene Krankheits- und Unfallkosten, im Steuerjahr in Rechnung gestellt: für die steuerpflichtigen Personen, Kinder mit Kinderabzug und unterstützte Personen |
| `medical_costs_amount` | amount | `CHF`, ab 0 | Krankheits- und Unfallkosten nach Abzug der Leistungen von Krankenkasse und anderen; mit den Mehrkosten einer ärztlich angeordneten Diät ausser bei Zöliakie, ohne behinderungsbedingte Kosten und ohne Heimkosten |
| `nanny` | yes_no |  | Nanny oder Au-pair für die Betreuung der Kinder |
| `nanny_net_wage` | amount | `CHF`, ab 0 | Nettolohn der Nanny bzw. des Au-pairs (Lohnausweis, Ziffer 11) |
| `donations` | yes_no |  | Vergabungen an Institutionen mit Sitz in der Schweiz, die wegen öffentlicher oder gemeinnütziger Zwecke steuerbefreit sind, oder an Bund, Kantone, Gemeinden und ihre Anstalten |
| `donations_amount` | amount | `CHF`, ab 0 | Vergabungen im Steuerjahr zusammen |
| `debt_interest` | yes_no |  | Private Schuldzinsen, z. B. Hypothekar-, Kredit-, Kontokorrent- und Verzugszinsen; ohne Leasingzinsen und ohne Zinsen der selbständigen Erwerbstätigkeit |
| `debt_interest_amount` | amount | `CHF`, ab 0 | Private Schuldzinsen, die im Steuerjahr fällig wurden |
| `real_estate` | yes_no |  | Besitzt privat ein Haus, eine Wohnung oder ein anderes Grundstück, auch ausserhalb des Kantons Bern; ohne Grundstücke im Geschäftsvermögen |

### Person (`person`, 85 Felder)

| Feld | Art | Werte bzw. Einheit und Grenzen | Beschreibung |
|---|---|---|---|
| `employment` | multi_choice | `employed_main`, `employed_side`, `self_employed_main`, `self_employed_side`, `not_employed`, `retired`; mindestens 1 | Erwerbssituation, ein oder mehrere Werte |
| `birth_year` | year | `calendar_year`, ab 1900 | Jahrgang |
| `age` | number, berechnet | `years`; aus `person.birth_year` | Alter, das die Person im Steuerjahr erreicht: Steuerjahr minus Jahrgang |
| `reference_age_year` | year | `calendar_year`, ab 1900 | Jahr, in dem die Person das AHV-Referenzalter erreicht |
| `years_since_reference_age` | number, berechnet | `years`; aus `person.reference_age_year` | Steuerjahr minus Jahr des AHV-Referenzalters: 0 im Jahr, in dem die Person es erreicht, negativ davor |
| `in_education` | yes_no |  | In Ausbildung |
| `unemployed` | yes_no |  | Arbeitslos |
| `unable_to_work` | yes_no |  | Ganz oder teilweise erwerbsunfähig |
| `unable_to_care` | yes_no |  | Wegen der Erwerbsunfähigkeit auch nicht in der Lage, die Kinder zu betreuen |
| `net_wage` | amount | `CHF`, ab 0 | Nettolohn aus unselbständigem Haupterwerb, alle Arbeitgeber zusammen (Lohnausweis, Ziffer 11) |
| `part_time` | yes_no |  | Unselbständiger Haupterwerb nur während eines Teils des Steuerjahres oder in Teilzeit |
| `side_net_wage` | amount | `CHF`, ab 0 | Nettolohn aus unselbständigem Nebenerwerb (Lohnausweis, Ziffer 11) |
| `self_employment_income` | amount | `CHF` | Einkommen aus selbständiger Erwerbstätigkeit: Saldo der Erfolgsrechnung nach den steuerlichen Berichtigungen, nach Abzug der persönlichen Beiträge an AHV, IV und EO und vor Abzug von Beiträgen an die Säule 3a; negativ bei einem Verlust |
| `replacement_income` | yes_no |  | Erwerbsersatzeinkommen, z. B. von der Arbeitslosenversicherung oder als Erwerbsausfallentschädigung |
| `replacement_income_amount` | amount | `CHF`, ab 0 | Erwerbsersatzeinkommen im Steuerjahr |
| `spouse_business` | yes_no |  | Arbeitet im Beruf, Geschäft oder Betrieb des Ehegatten mit oder ist mit ihm gemeinsam selbständig erwerbstätig |
| `spouse_business_wage` | yes_no |  | Erhält für diese Mitarbeit einen Lohn mit Lohnausweis; die AHV/IV-Beiträge werden auf den Namen dieser Person abgerechnet |
| `self_employment_form` | choice | `sole_proprietorship`, `partnership` | Form der selbständigen Erwerbstätigkeit: sole_proprietorship Einzelunternehmen; partnership Personengesellschaft (Kollektiv-, Kommandit- oder einfache Gesellschaft) |
| `agriculture` | yes_no |  | Selbständig in der Land- oder Forstwirtschaft |
| `pension_fund` | choice | `member`, `pensioner`, `none` | Pensionskasse (2. Säule): member aktiv versichert, auch über einen Nebenerwerb; pensioner nur noch passiv versichert, bezieht eine Rente; none keine Pensionskasse |
| `pension_fund_change` | yes_no |  | Wechsel im Steuerjahr zwischen einer Tätigkeit mit und einer ohne Pensionskasse |
| `pillar_3a` | yes_no |  | Beiträge an die Säule 3a im Steuerjahr einbezahlt |
| `pillar_3a_amount` | amount | `CHF`, ab 0 | Beiträge an die Säule 3a im Steuerjahr |
| `pillar_3a_buy_in` | yes_no |  | Einkauf in die Säule 3a (Nachzahlung für Jahre mit Lücken) |
| `pillar_3a_buy_in_amount` | amount | `CHF`, ab 0 | Einkauf in die Säule 3a im Steuerjahr |
| `pension_buy_in` | yes_no |  | Einkauf in die Pensionskasse, der nicht im Lohnausweis steht |
| `pension_buy_in_amount` | amount | `CHF`, ab 0 | Einkauf in die Pensionskasse im Steuerjahr |
| `pension_contributions` | yes_no |  | Beiträge an die 2. Säule, die nicht im Lohnausweis stehen, z. B. freiwillige Vorsorge Selbständiger |
| `pension_contributions_amount` | amount | `CHF`, ab 0 | Persönliche Beiträge an die 2. Säule ausserhalb des Lohnausweises; bei Selbständigen nur der Arbeitnehmeranteil |
| `ahv_non_employed` | yes_no |  | AHV/IV/EO-Beiträge als nichterwerbstätige Person oder wegen eines unbezahlten Erwerbsunterbruchs ohne Ersatzeinkünfte bezahlt |
| `ahv_non_employed_amount` | amount | `CHF`, ab 0 | AHV/IV/EO-Beiträge als nichterwerbstätige Person oder wegen eines unbezahlten Erwerbsunterbruchs im Steuerjahr |
| `workdays` | number | `days`, ganze Zahl, von 0 bis 366 | Arbeitstage im Steuerjahr, Homeoffice-Tage eingeschlossen |
| `home_office_days` | number | `days`, ganze Zahl, von 0 bis 366 | Davon Arbeitstage im Homeoffice |
| `commute` | multi_choice | `public_transport`, `bicycle`, `motorcycle`, `car`, `company_car` | Verkehrsmittel für den Arbeitsweg, mehrere Werte möglich; bicycle Velo, Motorfahrrad oder Motorrad mit gelbem Kontrollschild; motorcycle Motorrad mit weissem Kontrollschild; car privates Auto; company_car Geschäftsfahrzeug; leer zu Fuss |
| `public_transport_costs` | amount | `CHF`, ab 0 | Kosten des öffentlichen Verkehrs für den Arbeitsweg im Steuerjahr |
| `vehicle_distance` | number | ab 0 | Einfache Distanz zwischen Wohn- und Arbeitsstätte mit dem privaten Fahrzeug, in km |
| `vehicle_reasons` | multi_choice | `no_public_transport`, `illness`, `distance_to_stop`, `timetable` | Gründe für das private Fahrzeug, mehrere Werte möglich: no_public_transport kein öffentliches Verkehrsmittel; illness Krankheit oder Gebrechlichkeit; distance_to_stop beträchtliche Entfernung zur nächsten Haltestelle; timetable ungünstiger Fahrplan |
| `public_transport_extra_time` | number | `hours`, von 0 bis 24 | Zeitlicher Mehraufwand mit dem öffentlichen Verkehr pro Tag |
| `employer_pass` | yes_no |  | Generalabonnement oder Streckenabonnement der Arbeitgeberin, im Lohnausweis mit Kreuz im Feld F |
| `company_car_logbook` | yes_no |  | Geschäftsfahrzeug: Die private Nutzung ist zum effektiven Wert deklariert und mit Bordbuch nachgewiesen, nicht pauschal berechnet |
| `lunch_trips` | yes_no |  | Fährt über Mittag nach Hause |
| `work_break` | number | `hours`, von 0 bis 24 | Unterbruch zwischen zwei Arbeitseinsätzen am gleichen Tag |
| `higher_vehicle_costs` | yes_no |  | Höhere Kosten des privaten Fahrzeugs als nach Kilometeransatz, mit vollständigen Belegen |
| `higher_vehicle_costs_amount` | amount | `CHF`, ab 0 | Belegte Kosten des privaten Fahrzeugs für den Arbeitsweg |
| `meals_away` | yes_no |  | Kann eine Hauptmahlzeit wegen grosser Entfernung zwischen Wohn- und Arbeitsstätte oder kurzer Essenspause nicht zu Hause einnehmen |
| `shift_work` | yes_no |  | Durchgehende Schicht- oder Nachtarbeit |
| `staggered_hours` | choice | `none`, `one_meal`, `both_meals` | Gestaffelte (unregelmässige) Arbeitszeit: one_meal eine, both_meals beide Hauptmahlzeiten nicht zur üblichen Zeit zu Hause; none keine gestaffelte Arbeitszeit |
| `meal_subsidy` | yes_no |  | Die Arbeitgeberin verbilligt die Verpflegung, z. B. mit Gutscheinen oder Lunch-Checks, oder es gibt eine Kantine, ein Personalrestaurant oder eine Gaststätte der Arbeitgeberin |
| `meal_price` | amount | `CHF`, ab 0 | Preis, zu dem sich die Person bei der Arbeit verpflegen kann (Hauptmahlzeit) |
| `meal_expenses_paid` | yes_no |  | Spesen der Arbeitgeberin gelten die Verpflegungskosten ab |
| `weekly_stay` | yes_no |  | Auswärtiger Wochenaufenthalt: bleibt an den Arbeitstagen am Arbeitsort und übernachtet dort, kehrt aber regelmässig für die freien Tage an den Wohnsitz zurück |
| `weekly_stay_accommodation` | choice | `room`, `studio`, `flat` | Auswärtige Unterkunft: room Zimmer; studio Studio oder Einzimmerwohnung; flat grössere Wohnung |
| `weekly_stay_rent` | amount | `CHF`, ab 0 | Kosten der auswärtigen Unterkunft im Steuerjahr |
| `weekly_stay_kitchen` | yes_no |  | Die auswärtige Unterkunft hat eine Kochgelegenheit |
| `weekly_stay_travel_costs` | amount | `CHF`, ab 0 | Kosten der regelmässigen Heimkehr an den Wohnsitz und der Fahrten zum Arbeitsort im Steuerjahr |
| `other_professional_costs` | amount | `CHF`, ab 0 | Effektive übrige Berufskosten, z. B. Berufswerkzeuge, Fachliteratur, privates Arbeitszimmer, Berufskleider; ohne Computer und ohne Beiträge an Berufsverbände |
| `computer` | yes_no |  | Computer oder Software im Steuerjahr gekauft, hauptsächlich und regelmässig beruflich genutzt, von der Arbeitgeberin nicht zur Verfügung gestellt |
| `computer_amount` | amount | `CHF`, ab 0 | Kaufpreis von Computer oder Software |
| `association_fees` | yes_no |  | Mitgliederbeiträge an Berufsverbände |
| `association_fees_amount` | amount | `CHF`, ab 0 | Mitgliederbeiträge an Berufsverbände im Steuerjahr |
| `further_education` | yes_no |  | Selbst getragene Kosten einer berufsorientierten Aus- oder Weiterbildung, inkl. Umschulung |
| `further_education_amount` | amount | `CHF`, ab 0 | Kosten der Aus- oder Weiterbildung mit Rechnungsdatum im Steuerjahr, nach Abzug der Leistungen Dritter im Steuerjahr (Arbeitgeberin, Arbeitslosenversicherung, Stipendien) |
| `upper_secondary_degree` | yes_no |  | Erster Abschluss auf Sekundarstufe II: Matura, Fachmatur, eidgenössisches Berufsattest, eidgenössisches Fähigkeitszeugnis oder Fachmittelschulausweis |
| `party_contributions` | yes_no |  | Mitgliederbeiträge und Zuwendungen an politische Parteien |
| `party_contributions_amount` | amount | `CHF`, ab 0 | Mitgliederbeiträge und Zuwendungen an politische Parteien im Steuerjahr |
| `spouse_maintenance` | yes_no |  | Unterhaltsbeiträge an den geschiedenen oder getrennt lebenden Ehegatten, ohne Kapitalabfindung |
| `spouse_maintenance_amount` | amount | `CHF`, ab 0 | Unterhaltsbeiträge an den Ehegatten im Steuerjahr |
| `health_needs` | yes_no |  | Behinderung, Pflege oder ärztlich angeordnete Diät: Einstieg in die Fragen zur Gesundheit; die Regeln lesen das Feld nicht |
| `diet` | choice | `none`, `coeliac`, `diabetes`, `other` | Ärztlich angeordnete, lebensnotwendige Diät: coeliac Zöliakie; diabetes Diabetes; other eine andere; none keine |
| `diet_permanent` | yes_no |  | Die Diät ist andauernd |
| `disability_benefits` | yes_no |  | Bezieht Leistungen der Invalidenversicherung (IV) oder Hilfsmittel; die Hilflosenentschädigung steht im eigenen Feld |
| `helplessness_allowance` | choice | `none`, `light`, `medium`, `severe` | Hilflosenentschädigung: light leichten, medium mittleren, severe schweren Grades; none keine |
| `care` | choice | `none`, `spitex`, `nursing_home` | Pflege: spitex durch die Spitex; nursing_home im Alters- oder Pflegeheim; none keine |
| `care_level` | number | `level`, ganze Zahl, ab 0 | Pflegestufe im Alters- oder Pflegeheim |
| `care_minutes` | number | `minutes_per_day`, ganze Zahl, von 0 bis 1440 | Pflege- und Betreuungsaufwand pro Tag, im Heim oder durch die Spitex |
| `hearing_loss` | number | `decibel`, ab 0 | Hörverlust |
| `residual_vision` | number | `percent`, von 0 bis 100 | Sehrest bzw. Sehvermögen, das bleibt |
| `visual_field` | number | `degree`, von 0 bis 90 | Gesichtsfeld auf beiden Augen, Abstand vom Zentrum (ab 2027) |
| `dialysis` | yes_no |  | Ist auf Dialyse angewiesen |
| `interpreter_services` | yes_no |  | Ist wegen einer Behinderung regelmässig auf Dolmetschdienste angewiesen (ab 2027) |
| `medical_visits` | yes_no |  | Muss wegen einer Behinderung regelmässig medizinische Einrichtungen aufsuchen, in der Regel mindestens einmal pro Woche (ab 2027) |
| `disability_costs` | yes_no |  | Selbst getragene behinderungsbedingte Kosten, im Steuerjahr in Rechnung gestellt, ohne Heimkosten |
| `disability_costs_amount` | amount | `CHF`, ab 0 | Behinderungsbedingte Kosten nach Abzug der Leistungen von Krankenkasse und anderen, ohne Heimkosten |
| `nursing_home_costs` | amount | `CHF`, ab 0 | Selbst getragene Kosten des Alters- oder Pflegeheims im Steuerjahr |
| `nursing_home_disability` | yes_no |  | Der Heimaufenthalt geht direkt auf eine Behinderung zurück |

### Kind (`child`, 42 Felder)

| Feld | Art | Werte bzw. Einheit und Grenzen | Beschreibung |
|---|---|---|---|
| `birth_year` | year | `calendar_year`, ab 1900 | Jahrgang |
| `age` | number, berechnet | `years`; aus `child.birth_year` | Alter, das das Kind im Steuerjahr erreicht: Steuerjahr minus Jahrgang |
| `birth_month` | number | ganze Zahl, von 1 bis 12 | Geburtsmonat, nötig im Jahr, in dem das Kind eine Altersgrenze erreicht |
| `relationship` | choice | `own`, `stepchild`, `foster` | Kindesverhältnis: own eigenes, auch adoptiertes Kind, bei Ehepaaren gemeinsames; stepchild Kind nur eines der Ehegatten; foster Pflegekind |
| `other_parent` | choice | `spouse`, `partner`, `separate_household`, `none` | Der andere Elternteil: spouse der Ehegatte; partner die Partnerin oder der Partner im gleichen Haushalt (Konkubinat); separate_household lebt in einem anderen Haushalt; none es gibt keinen, z. B. weil er verstorben ist |
| `custody` | choice | `joint`, `mine`, `other_parent` | Elterliche Sorge: joint gemeinsam; mine allein bei mir bzw. uns; other_parent allein beim anderen Elternteil |
| `lives_with` | choice | `me`, `other_parent`, `alternating`, `elsewhere` | Wo das Kind am Ende des Steuerjahrs lebt bzw. gemeldet ist: me bei mir bzw. uns; other_parent beim anderen Elternteil; alternating abwechselnd bei beiden; elsewhere anderswo, z. B. in einer eigenen Wohnung |
| `maintenance` | choice | `by_me`, `to_me`, `none` | Unterhaltsbeiträge für das Kind (Kinderalimente) oder Unterhaltsleistungen an das volljährige Kind: by_me ich bzw. wir bezahlen sie; to_me ich bzw. wir erhalten sie; none keine |
| `maintenance_amount` | amount | `CHF`, ab 0 | Unterhaltsbeiträge bzw. -leistungen für das Kind im Steuerjahr, bezahlt oder erhalten |
| `kesb_approved` | yes_no |  | Im Konkubinat: Die Unterhaltsvereinbarung ist von der KESB genehmigt |
| `higher_net_income` | yes_no |  | Getrennt veranlagte Eltern: Ich habe das höhere Reineinkommen als der andere Elternteil |
| `higher_contributions` | yes_no |  | Volljähriges Kind, beide Eltern erbringen Unterhaltsleistungen: Meine Leistungen sind höher als die des anderen Elternteils |
| `education` | choice | `none`, `kindergarten`, `primary_school`, `lower_secondary_school`, `vocational`, `middle_school`, `university`, `higher_vocational` | Ausbildung im Steuerjahr: kindergarten Kindergarten; primary_school Primarschule; lower_secondary_school Oberstufe der Volksschule; vocational berufliche Grundbildung, z. B. Berufslehre; middle_school Gymnasium oder Fachmittelschule; university Universität oder Fachhochschule; higher_vocational höhere Berufsbildung; none keine |
| `first_education` | yes_no |  | Die Ausbildung ist eine Erstausbildung |
| `education_costs` | yes_no |  | Ausbildungskosten, die die Eltern tatsächlich tragen, z. B. Fahrkosten, Verpflegung, Schulmaterial, Schulgelder |
| `education_costs_amount` | amount | `CHF`, ab 0 | Ausbildungskosten im Steuerjahr |
| `income` | amount | `CHF`, ab 0 | Einkommen des Kindes im Steuerjahr, bei volljährigen Kindern nötig |
| `wealth` | amount | `CHF`, ab 0 | Vermögen des Kindes am Ende des Steuerjahrs, bei volljährigen Kindern nötig |
| `childcare` | yes_no |  | Entgeltliche Betreuung durch Dritte, z. B. Kita, Tagesschule, Tageseltern, Nanny oder Au-pair |
| `childcare_amount` | amount | `CHF`, ab 0 | Selbst getragene Kosten der Drittbetreuung im Steuerjahr, nach Abzug der Subventionen; ohne Verpflegung, ohne Ferienbetreuung und ohne Nanny oder Au-pair (household.nanny_net_wage) |
| `holiday_care` | yes_no |  | Betreuungsangebote in den Schulferien, z. B. Tagesferien oder Ferienlager |
| `holiday_care_amount` | amount | `CHF`, ab 0 | Kosten der Ferienbetreuung im Steuerjahr |
| `holiday_care_weeks` | number | ganze Zahl, von 0 bis 53 | Wochen mit Ferienbetreuung im Steuerjahr |
| `holiday_care_days` | number | `days`, ganze Zahl, von 0 bis 366 | Einzelne Wochentage mit Ferienbetreuung im Steuerjahr, ausserhalb ganzer Wochen |
| `health_needs` | yes_no |  | Behinderung, Pflege oder ärztlich angeordnete Diät: Einstieg in die Fragen zur Gesundheit; die Regeln lesen das Feld nicht |
| `diet` | choice | `none`, `coeliac`, `diabetes`, `other` | Ärztlich angeordnete, lebensnotwendige Diät: coeliac Zöliakie; diabetes Diabetes; other eine andere; none keine |
| `diet_permanent` | yes_no |  | Die Diät ist andauernd |
| `disability_benefits` | yes_no |  | Bezieht Leistungen der Invalidenversicherung (IV) oder Hilfsmittel; die Hilflosenentschädigung steht im eigenen Feld |
| `helplessness_allowance` | choice | `none`, `light`, `medium`, `severe` | Hilflosenentschädigung: light leichten, medium mittleren, severe schweren Grades; none keine |
| `care` | choice | `none`, `spitex`, `nursing_home` | Pflege: spitex durch die Spitex; nursing_home im Alters- oder Pflegeheim; none keine |
| `care_level` | number | `level`, ganze Zahl, ab 0 | Pflegestufe im Alters- oder Pflegeheim |
| `care_minutes` | number | `minutes_per_day`, ganze Zahl, von 0 bis 1440 | Pflege- und Betreuungsaufwand pro Tag, im Heim oder durch die Spitex |
| `hearing_loss` | number | `decibel`, ab 0 | Hörverlust |
| `residual_vision` | number | `percent`, von 0 bis 100 | Sehrest bzw. Sehvermögen, das bleibt |
| `visual_field` | number | `degree`, von 0 bis 90 | Gesichtsfeld auf beiden Augen, Abstand vom Zentrum (ab 2027) |
| `dialysis` | yes_no |  | Ist auf Dialyse angewiesen |
| `interpreter_services` | yes_no |  | Ist wegen einer Behinderung regelmässig auf Dolmetschdienste angewiesen (ab 2027) |
| `medical_visits` | yes_no |  | Muss wegen einer Behinderung regelmässig medizinische Einrichtungen aufsuchen, in der Regel mindestens einmal pro Woche (ab 2027) |
| `disability_costs` | yes_no |  | Selbst getragene behinderungsbedingte Kosten, im Steuerjahr in Rechnung gestellt, ohne Heimkosten |
| `disability_costs_amount` | amount | `CHF`, ab 0 | Behinderungsbedingte Kosten nach Abzug der Leistungen von Krankenkasse und anderen, ohne Heimkosten |
| `nursing_home_costs` | amount | `CHF`, ab 0 | Selbst getragene Kosten des Alters- oder Pflegeheims im Steuerjahr |
| `nursing_home_disability` | yes_no |  | Der Heimaufenthalt geht direkt auf eine Behinderung zurück |

### Unterstützte Person (`supported_person`, 13 Felder)

| Feld | Art | Werte bzw. Einheit und Grenzen | Beschreibung |
|---|---|---|---|
| `relationship` | choice | `child`, `descendant`, `parent`, `other_relative`, `partner`, `other` | Beziehung zur steuerpflichtigen Person: child eigenes Kind, z. B. volljährig ohne Ausbildung; descendant anderer Nachkomme, z. B. Enkelkind; parent Elternteil; other_relative andere verwandte Person; partner Partnerin oder Partner im Konkubinat; other andere Person |
| `incapacity` | choice | `minor`, `first_education`, `retirement_age`, `illness_or_disability`, `unemployed`, `single_parent`, `asylum_seeker`, `none` | Grund, weshalb die Person ganz oder teilweise erwerbsunfähig ist: minor minderjährig; first_education volljährig in Erstausbildung; retirement_age im Rentenalter; illness_or_disability Krankheit oder Behinderung; unemployed arbeitslos; single_parent alleinerziehend mit Betreuungspflichten; asylum_seeker asylsuchend und darf aus ausländerrechtlichen Gründen nicht arbeiten; none keiner |
| `marital_status` | choice | `single`, `married`, `separated`, `divorced`, `widowed` | Zivilstand der unterstützten Person; married gilt auch für die eingetragene Partnerschaft |
| `children_count` | number | `count`, ganze Zahl, ab 0 | Kinder der unterstützten Person, für die sie den Kinder- oder den Unterstützungsabzug geltend machen kann; sie erhöhen die Grenze für ihr Einkommen |
| `income` | amount | `CHF`, ab 0 | Einkommen der unterstützten Person im Steuerjahr; bei Verheirateten das Einkommen beider Ehegatten zusammen |
| `wealth` | amount | `CHF`, ab 0 | Reinvermögen der unterstützten Person |
| `abroad` | yes_no |  | Die unterstützte Person lebt im Ausland |
| `social_benefits` | choice | `none`, `social_assistance`, `supplementary_benefits` | Leistungen an die unterstützte Person: social_assistance Sozialhilfe; supplementary_benefits Ergänzungsleistungen; none keine |
| `care_needs` | multi_choice | `permanent_care`, `nursing_home`, `disability` | Pflege oder Behinderung, mehrere Werte möglich: permanent_care dauernd pflegebedürftig; nursing_home lebt auf Kosten der steuerpflichtigen Person in einem Heim oder an einem Pflegeplatz; disability Behinderung mit Mehrkosten |
| `lives_with_me` | yes_no |  | Die unterstützte Person lebt bei mir bzw. uns bzw. ist dort gemeldet |
| `support` | amount | `CHF`, ab 0 | Leistungen an die unterstützte Person im Steuerjahr, einschliesslich der Krankheits- und behinderungsbedingten Kosten, die ich bzw. wir für sie tragen; bei einem Ehepaar die Leistungen an beide zusammen |
| `consideration` | yes_no |  | Den Leistungen stehen Gegenleistungen gegenüber, z. B. die Führung des Haushalts |
| `disability_costs_amount` | amount | `CHF`, ab 0 | Selbst getragene behinderungsbedingte Kosten der unterstützten Person im Steuerjahr |

<!-- Ende der Feldliste -->
