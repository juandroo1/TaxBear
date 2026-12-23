using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Berufskosten;

/// <summary>
/// Fahrkosten zwischen Wohn- und Arbeitsstätte (abzuege.md, Abschnitt A, «Fahrkosten»; Entscheidungsprotokoll vom
/// 2026-12-12, Task 2.3). Es zählen die Kosten des öffentlichen Verkehrs, die Jahrespauschale für Velo, Motorfahrrad und
/// Motorrad mit gelbem Kontrollschild und für Auto oder Motorrad mit weissem Kontrollschild mit zulässigem Grund der
/// Kilometeransatz für einen Hin- und Rückweg je Arbeitstag am Arbeitsort, zusammen bis zum Höchstbetrag.
/// </summary>
internal sealed class FahrkostenRule : PersonRule
{
    private const string Max = "fahrkosten.max";
    private const string FlatRateBicycle = "fahrkosten.pauschale_gelbes_kontrollschild";
    private const string RateMotorcycle = "fahrkosten.km_ansatz_motorrad_weiss";
    private const string RateCar = "fahrkosten.km_ansatz_auto";
    private const string ExtraTime = "fahrkosten.mehraufwand_oev_stunden";

    /// <summary>Ein Hin- und Rückweg je Arbeitstag (WL 2026, S. 179); kein Betrag aus dem Steuerrecht.</summary>
    private const int TripsPerDay = 2;

    public override string Id => "fahrkosten";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        "household.persons",
        "person.employment",
        "person.spouse_business",
        "person.spouse_business_wage",
        "person.part_time",
        "person.weekly_stay",
        "person.workdays",
        "person.home_office_days",
        "person.commute",
        "person.public_transport_costs",
        "person.employer_pass",
        "person.vehicle_distance",
        "person.vehicle_reasons",
        "person.public_transport_extra_time",
        "person.higher_vehicle_costs",
        "person.higher_vehicle_costs_amount",
        "person.company_car_logbook",
        "person.lunch_trips",
        "person.work_break",
    ];

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Max),
        new(JurisdictionId.Be, FlatRateBicycle),
        new(JurisdictionId.Be, RateMotorcycle),
        new(JurisdictionId.Be, RateCar),
        new(JurisdictionId.Be, ExtraTime),
        new(JurisdictionId.Ch, Max),
        new(JurisdictionId.Ch, FlatRateBicycle),
        new(JurisdictionId.Ch, RateMotorcycle),
        new(JurisdictionId.Ch, RateCar),
    ];

    protected override LineDraft Evaluate(PersonContext person) =>
        ProfessionalCosts.Employed(person, Employment.EmployedMain, () => Commuting(person));

    private static LineDraft Commuting(PersonContext context)
    {
        var person = context.Person;

        // Beim Wochenaufenthalt zählen die Fahrten dort, zusammen mit der Heimkehr (BKV Art. 12 Abs. 4; EFD-VO Art. 9 Abs. 4).
        if (person.WeeklyStay.ValueOrNull == true || person.Commute.IsNotAsked || person.Commute.ValueOrNull == Commute.None)
        {
            return LineDraft.NotApplicable;
        }

        var max = context.Number(Max);
        var draft = person.Commute.IsUnknown
            ? LineDraft.Likely(max, null, MethodOf(context, max)).Open("person.commute", context.Scope)
            : Modes(context, person.Commute.Value, max);

        return person.WeeklyStay.IsUnknown ? draft.Open("person.weekly_stay", context.Scope) : draft;
    }

    private static LineDraft Modes(PersonContext context, Commute modes, decimal? max)
    {
        var person = context.Person;
        var parts = new List<Part>();
        var maybe = new List<string>();

        if ((modes & Commute.PublicTransport) != 0)
        {
            // Abonnement der Arbeitgeberin mit Kreuz im Feld F: kein Abzug für den öffentlichen Verkehr (WL 2026, S. 177).
            if (person.EmployerPass.IsUnknown)
            {
                maybe.Add("person.employer_pass");
            }
            else if (person.EmployerPass.ValueOrNull != true)
            {
                parts.Add(new Part(PartKind.PublicTransport, person.PublicTransportCosts.ValueOrNull));
            }
        }

        if ((modes & Commute.Bicycle) != 0)
        {
            // Teilzeit oder nur ein Teil des Jahres: Die Pauschale wird angemessen gekürzt, um wie viel, sagt keine Quelle.
            var flatRate = context.Number(FlatRateBicycle);
            parts.Add(new Part(PartKind.Bicycle, Conditions.YesOrUnknown(person.PartTime) ? null : flatRate));
        }

        if ((modes & (Commute.Car | Commute.Motorcycle)) != 0)
        {
            parts.Add(PrivateVehicle(context, modes));
        }

        if ((modes & Commute.CompanyCar) != 0)
        {
            // Mit pauschaler Berechnung der privaten Nutzung kein Abzug; mit Bordbuch abziehbar, ohne Betrag (BKV Art. 7a).
            if (person.CompanyCarLogbook.IsUnknown)
            {
                maybe.Add("person.company_car_logbook");
            }
            else if (person.CompanyCarLogbook.ValueOrNull == true)
            {
                parts.Add(new Part(PartKind.CompanyCar, null));
            }
        }

        if (parts.Count == 0)
        {
            var open = maybe.Count == 0 ? LineDraft.NotApplicable : LineDraft.Likely(max, null, MethodOf(context, max));
            return maybe.Aggregate(open, (draft, field) => draft.Open(field, context.Scope));
        }

        // Fahrten über Mittag und ein Unterbruch zwischen zwei Arbeitseinsätzen ändern die Zahl der Fahrten; TaxBear
        // rechnet sie nicht (BKV Art. 7 Abs. 4; WL 2026, S. 179).
        var special = Conditions.YesOrUnknown(person.LunchTrips) || person.WorkBreak.IsUnknown || person.WorkBreak.ValueOrNull > 0;
        decimal? sum = special || maybe.Count > 0 || parts.Exists(part => part.Amount is null) ? null : parts.Sum(part => part.Amount!.Value);
        var deductible = sum is { } total && max is { } cap ? Math.Min(total, cap) : (decimal?)null;
        var calculation = deductible is null ? MethodOf(context, max) : CalculationOf(parts, sum!.Value, max!.Value);
        var line = LineDraft.Likely(max, deductible, calculation) with { Pending = Pending(context, parts, computable: !special && maybe.Count == 0) };

        if (!context.IsFederal)
        {
            return line;
        }

        // Bund: Sind die Gründe für das private Fahrzeug offen, kann mit höheren Kosten «Bitte prüfen» gelten; die Antworten
        // bleiben offen (Plan 002, Entscheidungsprotokoll vom 2026-12-21, Task 002/4.5).
        if (parts.Exists(part => part.ReasonOpen))
        {
            return person.HigherVehicleCosts switch
            {
                { IsUnknown: true } => line.Open("person.vehicle_reasons", context.Scope).Open("person.higher_vehicle_costs", context.Scope),
                var higher when higher.ValueOrNull == true => line.Open("person.vehicle_reasons", context.Scope),
                _ => line,
            };
        }

        if (!parts.Exists(part => part.ByKilometer))
        {
            return line;
        }

        // Bund: Höhere Kosten des privaten Fahrzeugs ergeben «Bitte prüfen» mit dem Betrag nach Kilometeransatz (Frage 8).
        return person.HigherVehicleCosts switch
        {
            { IsUnknown: true } => line.Open("person.higher_vehicle_costs", context.Scope, keepDeductible: true),
            var higher when higher.ValueOrNull == true => line.Check("bitte_pruefen_hoehere_kosten_bund", keepDeductible: true),
            _ => line,
        };
    }

    /// <summary>
    /// Eingetragene Kosten, mit denen die Zeile nicht rechnet, und was dafür fehlt. Wo ein Verkehrsmittel auch mit weiteren
    /// Angaben keinen Betrag hat, z. B. ohne zulässigen Grund für das private Fahrzeug, fehlt nichts.
    /// </summary>
    private static PendingAmount? Pending(PersonContext context, List<Part> parts, bool computable)
    {
        var person = context.Person;
        var solvable = computable && parts.TrueForAll(part => part.Amount is not null || part.Kind == PartKind.PublicTransport || (part.ByKilometer && !person.HigherVehicleCosts.IsUnknown));
        var vehicle = parts.Exists(part => part.ByKilometer);
        return PendingAmount.Of(
            [person.PublicTransportCosts, person.HigherVehicleCostsAmount],
            (solvable && parts.Exists(part => part.Kind == PartKind.PublicTransport && part.Amount is null), "person.public_transport_costs", context.Scope),
            (solvable && vehicle && !person.VehicleDistance.IsAnswered, "person.vehicle_distance", context.Scope),
            (solvable && vehicle && ProfessionalCosts.DaysAtWork(person) is null, "person.workdays", context.Scope),
            (solvable && vehicle && context.IsCanton && Conditions.Holds(person.HigherVehicleCosts) == true && !person.HigherVehicleCostsAmount.IsAnswered, "person.higher_vehicle_costs_amount", context.Scope));
    }

    /// <summary>
    /// Auto oder Motorrad mit weissem Kontrollschild: der Kilometeransatz nur mit einem zulässigen Grund, sonst zählen die
    /// Kosten des öffentlichen Verkehrs, die TaxBear nicht kennt. Beim Kanton zählen belegte höhere Kosten (StG Art. 31
    /// Abs. 2).
    /// </summary>
    private static Part PrivateVehicle(PersonContext context, Commute modes)
    {
        var person = context.Person;
        var car = (modes & Commute.Car) != 0;
        if (car && (modes & Commute.Motorcycle) != 0)
        {
            return new Part(PartKind.PrivateVehicle, null);
        }

        if (!ValidReason(context))
        {
            return new Part(PartKind.PrivateVehicle, null, ReasonOpen: person.VehicleReasons.IsUnknown);
        }

        var rate = context.Number(car ? RateCar : RateMotorcycle);
        var days = ProfessionalCosts.DaysAtWork(person);
        var distance = person.VehicleDistance.ValueOrNull;
        var vehicle = days is { } d && distance is { } km && rate is { } r ? new Vehicle(d, TripsPerDay * km, r) : null;
        if (!context.IsCanton)
        {
            return new Part(PartKind.PrivateVehicle, vehicle?.Amount, vehicle, ByKilometer: true);
        }

        return person.HigherVehicleCosts switch
        {
            { IsUnknown: true } => new Part(PartKind.PrivateVehicle, null, vehicle, ByKilometer: true),
            var higher when higher.ValueOrNull == true => person.HigherVehicleCostsAmount.ValueOrNull is { } receipts && vehicle is not null
                ? new Part(PartKind.PrivateVehicle, Math.Max(receipts, vehicle.Amount), vehicle, HigherCosts: receipts > vehicle.Amount, ByKilometer: true)
                : new Part(PartKind.PrivateVehicle, null, vehicle, ByKilometer: true),
            _ => new Part(PartKind.PrivateVehicle, vehicle?.Amount, vehicle, ByKilometer: true),
        };
    }

    /// <summary>
    /// Zulässige Gründe für das private Fahrzeug (BKV Art. 7 Abs. 3; EFD-VO Art. 5 Abs. 2 Bst. b; WL 2026, S. 178; WL 2a,
    /// Ziffer 10). Den ungünstigen Fahrplan lässt der Kanton nur mit einem Mehraufwand über dem Parameter gelten, solange
    /// dessen Wert fehlt nie.
    /// </summary>
    private static bool ValidReason(PersonContext context)
    {
        var reasons = context.Person.VehicleReasons;
        if (!reasons.IsAnswered)
        {
            return false;
        }

        if ((reasons.Value & (VehicleReasons.NoPublicTransport | VehicleReasons.Illness | VehicleReasons.DistanceToStop)) != 0)
        {
            return true;
        }

        if ((reasons.Value & VehicleReasons.Timetable) == 0)
        {
            return false;
        }

        if (context.IsFederal)
        {
            return true;
        }

        return context.IsCanton
            && context.Number(ExtraTime) is { } threshold
            && context.Person.PublicTransportExtraTime.ValueOrNull > threshold;
    }

    private static Calculation? CalculationOf(List<Part> parts, decimal sum, decimal max)
    {
        if (parts.Count > 1)
        {
            return Values.Calculation("summe", Values.Chf("kosten", sum), Values.Chf("hoechstbetrag", max));
        }

        var part = parts[0];
        return part.Kind switch
        {
            PartKind.PublicTransport => Values.Calculation("oev", Values.Chf("kosten", sum), Values.Chf("hoechstbetrag", max)),
            PartKind.Bicycle => Values.Calculation("velo", Values.Chf("kosten", sum), Values.Chf("hoechstbetrag", max)),
            PartKind.PrivateVehicle when part.HigherCosts => Values.Calculation(
                "hoehere_kosten",
                Values.Chf("kosten", sum),
                Values.Chf("kilometerbetrag", part.Vehicle!.Amount),
                Values.Chf("hoechstbetrag", max)),
            PartKind.PrivateVehicle => Values.Calculation(
                "fahrzeug",
                Values.Of("tage", part.Vehicle!.Days, Unit.Days),
                Values.Number("strecke", part.Vehicle.Distance),
                Values.Of("ansatz", part.Vehicle.Rate, Unit.ChfPerKm),
                Values.Chf("kosten", sum),
                Values.Chf("hoechstbetrag", max)),
            _ => null,
        };
    }

    /// <summary>Berechnungsweise ohne Beträge der Person (AK-2.3).</summary>
    private static Calculation? MethodOf(PersonContext context, decimal? max) => Values.Calculation(
        "berechnungsweise",
        Values.Chf("pauschale_velo", context.Number(FlatRateBicycle)),
        Values.Of("ansatz_auto", context.Number(RateCar), Unit.ChfPerKm),
        Values.Of("ansatz_motorrad", context.Number(RateMotorcycle), Unit.ChfPerKm),
        Values.Chf("hoechstbetrag", max));

    private enum PartKind
    {
        PublicTransport,
        Bicycle,
        PrivateVehicle,
        CompanyCar,
    }

    /// <summary>
    /// Ein Verkehrsmittel mit seinem Betrag, falls bestimmt. Beim privaten Fahrzeug: <see cref="ByKilometer"/>, wenn der
    /// Kilometeransatz gilt, <see cref="HigherCosts"/>, wenn beim Kanton belegte höhere Kosten zählen, und
    /// <see cref="ReasonOpen"/>, wenn die Gründe «weiss nicht» sind.
    /// </summary>
    private sealed record Part(
        PartKind Kind, decimal? Amount, Vehicle? Vehicle = null, bool HigherCosts = false, bool ByKilometer = false, bool ReasonOpen = false);

    /// <summary>Kilometeransatz: Tage am Arbeitsort, Strecke für Hin- und Rückweg und Ansatz.</summary>
    private sealed record Vehicle(decimal Days, decimal Distance, decimal Rate)
    {
        public decimal Amount => Days * Distance * Rate;
    }
}
