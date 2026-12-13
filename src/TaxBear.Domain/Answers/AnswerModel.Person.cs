using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

public static partial class AnswerModel
{
    /// <summary>
    /// Person: Erwerb und Einkommen, Selbständige, Vorsorge, Arbeitsweg, Verpflegung, Wochenaufenthalt, übrige
    /// Berufskosten, Weiterbildung, Zuwendungen und Unterhalt, Gesundheit (<c>abzuege.md</c>, Abschnitte A bis H, K und L).
    /// </summary>
    private static IEnumerable<FieldDefinition> PersonFields()
    {
        var f = new FieldFactory<PersonAnswers>(ScopeKind.Person);
        return
        [
            // Erwerb und Einkommen
            f.MultiChoice(
                "employment",
                "Erwerbssituation, mehrere Werte möglich",
                AnswerNames.Employment,
                static p => p.Employment,
                static (p, v) => p with { Employment = v }),
            f.Year(
                "birth_year",
                "Jahrgang",
                static p => p.BirthYear,
                static (p, v) => p with { BirthYear = v }),
            f.Derived(
                "age",
                "Alter, das die Person im Steuerjahr erreicht: Steuerjahr minus Jahrgang",
                Unit.Years,
                ["person.birth_year"],
                static (p, taxYear) => p.AgeIn(taxYear)),
            f.Year(
                "reference_age_year",
                "Jahr, in dem die Person das AHV-Referenzalter erreicht",
                static p => p.ReferenceAgeYear,
                static (p, v) => p with { ReferenceAgeYear = v }),
            f.Derived(
                "years_since_reference_age",
                "Steuerjahr minus Jahr des AHV-Referenzalters: 0 im Jahr, in dem die Person es erreicht, negativ davor",
                Unit.Years,
                ["person.reference_age_year"],
                static (p, taxYear) => p.YearsSinceReferenceAgeIn(taxYear)),
            f.YesNo(
                "in_education",
                "In Ausbildung",
                static p => p.InEducation,
                static (p, v) => p with { InEducation = v }),
            f.YesNo(
                "unemployed",
                "Arbeitslos",
                static p => p.Unemployed,
                static (p, v) => p with { Unemployed = v }),
            f.YesNo(
                "unable_to_work",
                "Ganz oder teilweise erwerbsunfähig",
                static p => p.UnableToWork,
                static (p, v) => p with { UnableToWork = v }),
            f.YesNo(
                "unable_to_care",
                "Wegen der Erwerbsunfähigkeit auch nicht in der Lage, die Kinder zu betreuen",
                static p => p.UnableToCare,
                static (p, v) => p with { UnableToCare = v }),
            f.Amount(
                "net_wage",
                "Nettolohn aus unselbständigem Haupterwerb, alle Arbeitgeber zusammen (Lohnausweis, Ziffer 11)",
                static p => p.NetWage,
                static (p, v) => p with { NetWage = v }),
            f.YesNo(
                "part_time",
                "Unselbständiger Haupterwerb nur während eines Teils des Steuerjahres oder in Teilzeit",
                static p => p.PartTime,
                static (p, v) => p with { PartTime = v }),
            f.Amount(
                "side_net_wage",
                "Nettolohn aus unselbständigem Nebenerwerb (Lohnausweis, Ziffer 11)",
                static p => p.SideNetWage,
                static (p, v) => p with { SideNetWage = v }),
            f.SignedAmount(
                "self_employment_income",
                "Einkommen aus selbständiger Erwerbstätigkeit: Saldo der Erfolgsrechnung nach den steuerlichen Berichtigungen, nach "
                + "Abzug der persönlichen Beiträge an AHV, IV und EO und vor Abzug von Beiträgen an die Säule 3a; negativ bei einem "
                + "Verlust",
                static p => p.SelfEmploymentIncome,
                static (p, v) => p with { SelfEmploymentIncome = v }),
            f.YesNo(
                "replacement_income",
                "Erwerbsersatzeinkommen, z. B. von der Arbeitslosenversicherung oder als Erwerbsausfallentschädigung",
                static p => p.ReplacementIncome,
                static (p, v) => p with { ReplacementIncome = v }),
            f.Amount(
                "replacement_income_amount",
                "Erwerbsersatzeinkommen im Steuerjahr",
                static p => p.ReplacementIncomeAmount,
                static (p, v) => p with { ReplacementIncomeAmount = v }),
            f.YesNo(
                "spouse_business",
                "Arbeitet im Beruf, Geschäft oder Betrieb des Ehegatten mit oder ist mit ihm gemeinsam selbständig erwerbstätig",
                static p => p.SpouseBusiness,
                static (p, v) => p with { SpouseBusiness = v }),
            f.YesNo(
                "spouse_business_wage",
                "Erhält für diese Mitarbeit einen Lohn mit Lohnausweis; die AHV/IV-Beiträge werden auf den Namen dieser Person "
                + "abgerechnet",
                static p => p.SpouseBusinessWage,
                static (p, v) => p with { SpouseBusinessWage = v }),

            // Selbständige
            f.Choice(
                "self_employment_form",
                "Form der selbständigen Erwerbstätigkeit: sole_proprietorship Einzelunternehmen; partnership "
                + "Personengesellschaft (Kollektiv-, Kommandit- oder einfache Gesellschaft)",
                AnswerNames.SelfEmploymentForm,
                static p => p.SelfEmploymentForm,
                static (p, v) => p with { SelfEmploymentForm = v }),
            f.YesNo(
                "agriculture",
                "Selbständig in der Land- oder Forstwirtschaft",
                static p => p.Agriculture,
                static (p, v) => p with { Agriculture = v }),

            // Vorsorge
            f.Choice(
                "pension_fund",
                "Pensionskasse (2. Säule): member aktiv versichert, auch über einen Nebenerwerb; pensioner nur noch passiv "
                + "versichert, bezieht eine Rente; none keine Pensionskasse",
                AnswerNames.PensionFund,
                static p => p.PensionFund,
                static (p, v) => p with { PensionFund = v }),
            f.YesNo(
                "pension_fund_change",
                "Wechsel im Steuerjahr zwischen einer Tätigkeit mit und einer ohne Pensionskasse",
                static p => p.PensionFundChange,
                static (p, v) => p with { PensionFundChange = v }),
            f.YesNo(
                "pillar_3a",
                "Beiträge an die Säule 3a im Steuerjahr einbezahlt",
                static p => p.Pillar3a,
                static (p, v) => p with { Pillar3a = v }),
            f.Amount(
                "pillar_3a_amount",
                "Beiträge an die Säule 3a im Steuerjahr",
                static p => p.Pillar3aAmount,
                static (p, v) => p with { Pillar3aAmount = v }),
            f.YesNo(
                "pillar_3a_buy_in",
                "Einkauf in die Säule 3a (Nachzahlung für Jahre mit Lücken)",
                static p => p.Pillar3aBuyIn,
                static (p, v) => p with { Pillar3aBuyIn = v }),
            f.Amount(
                "pillar_3a_buy_in_amount",
                "Einkauf in die Säule 3a im Steuerjahr",
                static p => p.Pillar3aBuyInAmount,
                static (p, v) => p with { Pillar3aBuyInAmount = v }),
            f.YesNo(
                "pension_buy_in",
                "Einkauf in die Pensionskasse, der nicht im Lohnausweis steht",
                static p => p.PensionBuyIn,
                static (p, v) => p with { PensionBuyIn = v }),
            f.Amount(
                "pension_buy_in_amount",
                "Einkauf in die Pensionskasse im Steuerjahr",
                static p => p.PensionBuyInAmount,
                static (p, v) => p with { PensionBuyInAmount = v }),
            f.YesNo(
                "pension_contributions",
                "Beiträge an die 2. Säule, die nicht im Lohnausweis stehen, z. B. freiwillige Vorsorge Selbständiger",
                static p => p.PensionContributions,
                static (p, v) => p with { PensionContributions = v }),
            f.Amount(
                "pension_contributions_amount",
                "Persönliche Beiträge an die 2. Säule ausserhalb des Lohnausweises; bei Selbständigen nur der Arbeitnehmeranteil",
                static p => p.PensionContributionsAmount,
                static (p, v) => p with { PensionContributionsAmount = v }),
            f.YesNo(
                "pension_contributions_booked",
                "Die persönlichen Beiträge an die 2. Säule sind in der Geschäftsbuchhaltung enthalten",
                static p => p.PensionContributionsBooked,
                static (p, v) => p with { PensionContributionsBooked = v }),
            f.YesNo(
                "ahv_non_employed",
                "AHV/IV/EO-Beiträge als nichterwerbstätige Person oder wegen eines unbezahlten Erwerbsunterbruchs ohne "
                + "Ersatzeinkünfte bezahlt",
                static p => p.AhvNonEmployed,
                static (p, v) => p with { AhvNonEmployed = v }),
            f.Amount(
                "ahv_non_employed_amount",
                "AHV/IV/EO-Beiträge als nichterwerbstätige Person oder wegen eines unbezahlten Erwerbsunterbruchs im Steuerjahr",
                static p => p.AhvNonEmployedAmount,
                static (p, v) => p with { AhvNonEmployedAmount = v }),

            // Arbeitsweg
            f.Integer(
                "workdays",
                "Arbeitstage im Steuerjahr, Homeoffice-Tage eingeschlossen",
                Unit.Days,
                NumberLimits.NonNegativeInteger(366),
                static p => p.Workdays,
                static (p, v) => p with { Workdays = v }),
            f.Integer(
                "home_office_days",
                "Davon Arbeitstage im Homeoffice",
                Unit.Days,
                NumberLimits.NonNegativeInteger(366),
                static p => p.HomeOfficeDays,
                static (p, v) => p with { HomeOfficeDays = v }),
            f.MultiChoice(
                "commute",
                "Verkehrsmittel für den Arbeitsweg, mehrere Werte möglich; bicycle Velo, Motorfahrrad oder Motorrad mit gelbem "
                + "Kontrollschild; motorcycle Motorrad mit weissem Kontrollschild; car privates Auto; company_car "
                + "Geschäftsfahrzeug; leer zu Fuss",
                AnswerNames.Commute,
                static p => p.Commute,
                static (p, v) => p with { Commute = v }),
            f.Amount(
                "public_transport_costs",
                "Kosten des öffentlichen Verkehrs für den Arbeitsweg im Steuerjahr",
                static p => p.PublicTransportCosts,
                static (p, v) => p with { PublicTransportCosts = v }),
            f.Number(
                "vehicle_distance",
                "Einfache Distanz zwischen Wohn- und Arbeitsstätte mit dem privaten Fahrzeug, in km",
                unit: null,
                NumberLimits.NonNegative,
                static p => p.VehicleDistance,
                static (p, v) => p with { VehicleDistance = v }),
            f.MultiChoice(
                "vehicle_reasons",
                "Gründe für das private Fahrzeug, mehrere Werte möglich: no_public_transport kein öffentliches Verkehrsmittel; "
                + "illness Krankheit oder Gebrechlichkeit; distance_to_stop beträchtliche Entfernung zur nächsten Haltestelle; "
                + "timetable ungünstiger Fahrplan",
                AnswerNames.VehicleReasons,
                static p => p.VehicleReasons,
                static (p, v) => p with { VehicleReasons = v }),
            f.Number(
                "public_transport_extra_time",
                "Zeitlicher Mehraufwand mit dem öffentlichen Verkehr pro Tag",
                Unit.Hours,
                new NumberLimits(0, 24),
                static p => p.PublicTransportExtraTime,
                static (p, v) => p with { PublicTransportExtraTime = v }),
            f.YesNo(
                "employer_pass",
                "Generalabonnement oder Streckenabonnement der Arbeitgeberin, im Lohnausweis mit Kreuz im Feld F",
                static p => p.EmployerPass,
                static (p, v) => p with { EmployerPass = v }),
            f.YesNo(
                "company_car_logbook",
                "Geschäftsfahrzeug: Die private Nutzung ist zum effektiven Wert deklariert und mit Bordbuch nachgewiesen, nicht "
                + "pauschal berechnet",
                static p => p.CompanyCarLogbook,
                static (p, v) => p with { CompanyCarLogbook = v }),
            f.YesNo(
                "lunch_trips",
                "Fährt über Mittag nach Hause",
                static p => p.LunchTrips,
                static (p, v) => p with { LunchTrips = v }),
            f.Number(
                "work_break",
                "Unterbruch zwischen zwei Arbeitseinsätzen am gleichen Tag",
                Unit.Hours,
                new NumberLimits(0, 24),
                static p => p.WorkBreak,
                static (p, v) => p with { WorkBreak = v }),
            f.YesNo(
                "higher_vehicle_costs",
                "Höhere Kosten des privaten Fahrzeugs als nach Kilometeransatz, mit vollständigen Belegen",
                static p => p.HigherVehicleCosts,
                static (p, v) => p with { HigherVehicleCosts = v }),
            f.Amount(
                "higher_vehicle_costs_amount",
                "Belegte Kosten des privaten Fahrzeugs für den Arbeitsweg",
                static p => p.HigherVehicleCostsAmount,
                static (p, v) => p with { HigherVehicleCostsAmount = v }),

            // Verpflegung
            f.YesNo(
                "meals_away",
                "Kann eine Hauptmahlzeit wegen grosser Entfernung zwischen Wohn- und Arbeitsstätte oder kurzer Essenspause nicht "
                + "zu Hause einnehmen",
                static p => p.MealsAway,
                static (p, v) => p with { MealsAway = v }),
            f.YesNo(
                "shift_work",
                "Durchgehende Schicht- oder Nachtarbeit",
                static p => p.ShiftWork,
                static (p, v) => p with { ShiftWork = v }),
            f.Choice(
                "staggered_hours",
                "Gestaffelte (unregelmässige) Arbeitszeit: one_meal eine, both_meals beide Hauptmahlzeiten nicht zur üblichen "
                + "Zeit zu Hause; none keine gestaffelte Arbeitszeit",
                AnswerNames.StaggeredHours,
                static p => p.StaggeredHours,
                static (p, v) => p with { StaggeredHours = v }),
            f.YesNo(
                "meal_subsidy",
                "Die Arbeitgeberin verbilligt die Verpflegung, z. B. mit Gutscheinen oder Lunch-Checks, oder es gibt eine Kantine, "
                + "ein Personalrestaurant oder eine Gaststätte der Arbeitgeberin",
                static p => p.MealSubsidy,
                static (p, v) => p with { MealSubsidy = v }),
            f.Amount(
                "meal_price",
                "Preis, zu dem sich die Person bei der Arbeit verpflegen kann (Hauptmahlzeit)",
                static p => p.MealPrice,
                static (p, v) => p with { MealPrice = v }),
            f.YesNo(
                "meal_expenses_paid",
                "Spesen der Arbeitgeberin gelten die Verpflegungskosten ab",
                static p => p.MealExpensesPaid,
                static (p, v) => p with { MealExpensesPaid = v }),

            // Wochenaufenthalt
            f.YesNo(
                "weekly_stay",
                "Auswärtiger Wochenaufenthalt: bleibt an den Arbeitstagen am Arbeitsort und übernachtet dort, kehrt aber "
                + "regelmässig für die freien Tage an den Wohnsitz zurück",
                static p => p.WeeklyStay,
                static (p, v) => p with { WeeklyStay = v }),
            f.Choice(
                "weekly_stay_accommodation",
                "Auswärtige Unterkunft: room Zimmer; studio Studio oder Einzimmerwohnung; flat grössere Wohnung",
                AnswerNames.Accommodation,
                static p => p.WeeklyStayAccommodation,
                static (p, v) => p with { WeeklyStayAccommodation = v }),
            f.Amount(
                "weekly_stay_rent",
                "Kosten der auswärtigen Unterkunft im Steuerjahr",
                static p => p.WeeklyStayRent,
                static (p, v) => p with { WeeklyStayRent = v }),
            f.YesNo(
                "weekly_stay_kitchen",
                "Die auswärtige Unterkunft hat eine Kochgelegenheit",
                static p => p.WeeklyStayKitchen,
                static (p, v) => p with { WeeklyStayKitchen = v }),
            f.Amount(
                "weekly_stay_travel_costs",
                "Kosten der regelmässigen Heimkehr an den Wohnsitz und der Fahrten zum Arbeitsort im Steuerjahr",
                static p => p.WeeklyStayTravelCosts,
                static (p, v) => p with { WeeklyStayTravelCosts = v }),

            // Übrige Berufskosten
            f.Amount(
                "other_professional_costs",
                "Effektive übrige Berufskosten, z. B. Berufswerkzeuge, Fachliteratur, privates Arbeitszimmer, Berufskleider; "
                + "ohne Computer und ohne Beiträge an Berufsverbände",
                static p => p.OtherProfessionalCosts,
                static (p, v) => p with { OtherProfessionalCosts = v }),
            f.YesNo(
                "computer",
                "Computer oder Software im Steuerjahr gekauft, hauptsächlich und regelmässig beruflich genutzt, von der "
                + "Arbeitgeberin nicht zur Verfügung gestellt",
                static p => p.Computer,
                static (p, v) => p with { Computer = v }),
            f.Amount(
                "computer_amount",
                "Kaufpreis von Computer oder Software",
                static p => p.ComputerAmount,
                static (p, v) => p with { ComputerAmount = v }),
            f.YesNo(
                "association_fees",
                "Mitgliederbeiträge an Berufsverbände",
                static p => p.AssociationFees,
                static (p, v) => p with { AssociationFees = v }),
            f.Amount(
                "association_fees_amount",
                "Mitgliederbeiträge an Berufsverbände im Steuerjahr",
                static p => p.AssociationFeesAmount,
                static (p, v) => p with { AssociationFeesAmount = v }),

            // Weiterbildung
            f.YesNo(
                "further_education",
                "Selbst getragene Kosten einer berufsorientierten Aus- oder Weiterbildung, inkl. Umschulung",
                static p => p.FurtherEducation,
                static (p, v) => p with { FurtherEducation = v }),
            f.Amount(
                "further_education_amount",
                "Kosten der Aus- oder Weiterbildung mit Rechnungsdatum im Steuerjahr, nach Abzug der Leistungen Dritter "
                + "(Arbeitgeberin, Arbeitslosenversicherung, Stipendien)",
                static p => p.FurtherEducationAmount,
                static (p, v) => p with { FurtherEducationAmount = v }),
            f.YesNo(
                "upper_secondary_degree",
                "Erster Abschluss auf Sekundarstufe II: Matura, Fachmatur, eidgenössisches Berufsattest, eidgenössisches "
                + "Fähigkeitszeugnis oder Fachmittelschulausweis",
                static p => p.UpperSecondaryDegree,
                static (p, v) => p with { UpperSecondaryDegree = v }),

            // Zuwendungen und Unterhalt
            f.YesNo(
                "party_contributions",
                "Mitgliederbeiträge und Zuwendungen an politische Parteien",
                static p => p.PartyContributions,
                static (p, v) => p with { PartyContributions = v }),
            f.Amount(
                "party_contributions_amount",
                "Mitgliederbeiträge und Zuwendungen an politische Parteien im Steuerjahr",
                static p => p.PartyContributionsAmount,
                static (p, v) => p with { PartyContributionsAmount = v }),
            f.YesNo(
                "spouse_maintenance",
                "Unterhaltsbeiträge an den geschiedenen oder getrennt lebenden Ehegatten, ohne Kapitalabfindung",
                static p => p.SpouseMaintenance,
                static (p, v) => p with { SpouseMaintenance = v }),
            f.Amount(
                "spouse_maintenance_amount",
                "Unterhaltsbeiträge an den Ehegatten im Steuerjahr",
                static p => p.SpouseMaintenanceAmount,
                static (p, v) => p with { SpouseMaintenanceAmount = v }),

            // Gesundheit
            .. HealthFields(f, static p => p.Health, static (p, health) => p with { Health = health }),
        ];
    }
}
