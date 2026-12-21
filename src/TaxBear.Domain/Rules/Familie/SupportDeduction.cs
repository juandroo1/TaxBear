using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Prüfung des Unterstützungsabzugs für eine unterstützte Person oder ein Kind bei einer Steuerhoheit (abzuege.md, Abschnitt
/// K; Entscheidungsprotokoll vom 2026-12-13, Task 2.8). Die Regel des Unterstützungsabzugs bildet daraus ihre Zeilen; andere
/// Regeln lesen den Status, z. B. für den Kinder-Haushaltsabzug, den Zuschlag beim Versicherungsabzug oder die halben Abzüge
/// nach StG Art. 40 Abs. 9. Die Texte für «Bitte prüfen» sind die des Eintrags <c>unterstuetzungsabzug</c>.
/// </summary>
internal static class SupportDeduction
{
    public const string Amount = "unterstuetzungsabzug.betrag";
    public const string IncomeLimitSingle = "unterstuetzung.einkommen_grenze_alleinstehend";
    public const string IncomeLimitMarried = "unterstuetzung.einkommen_grenze_verheiratet";
    public const string IncomePerChild = "unterstuetzung.einkommen_zuschlag_kind";
    public const string WealthLimit = "unterstuetzung.vermoegen_grenze";

    private const string UnemployedCantonMessage = "bitte_pruefen_arbeitslos_kanton";
    private const string FederalMessage = "bitte_pruefen_arbeitslos_alleinerziehend_bund";
    private const string MinorMessage = "bitte_pruefen_minderjaehrig";
    private const string AbroadMessage = "bitte_pruefen_ausland";
    private const string CoupleMessage = "bitte_pruefen_ehepaar";
    private const string ChildSurchargeMessage = "bitte_pruefen_zuschlag_kind";
    private const string DisabledDescendantMessage = "bitte_pruefen_behinderte_nachkommen_kanton";
    private const string ChildContributionMessage = "bitte_pruefen_leistungen_kind";
    private const string FosterMessage = "bitte_pruefen_pflegekind";
    private const string ChildDeductionMessage = "bitte_pruefen_kinderabzug";

    /// <summary>Parameter der Prüfung, beim Kanton und beim Bund.</summary>
    public static IReadOnlyList<string> Keys { get; } = [Amount, IncomeLimitSingle, IncomeLimitMarried, IncomePerChild, WealthLimit];

    /// <summary>Eingaben, aus denen <see cref="ForSupportedPerson(SupportedPersonContext)"/> liest.</summary>
    public static IReadOnlyCollection<string> SupportedPersonFields { get; } =
    [
        "household.supported_persons",
        "supported_person.relationship",
        "supported_person.incapacity",
        "supported_person.marital_status",
        "supported_person.children_count",
        "supported_person.income",
        "supported_person.wealth",
        "supported_person.abroad",
        "supported_person.social_benefits",
        "supported_person.care_needs",
        "supported_person.support",
        "supported_person.consideration",
    ];

    /// <summary>Eingaben, aus denen <see cref="ForChild(ChildContext)"/> liest.</summary>
    public static IReadOnlyCollection<string> ChildFields { get; } =
        [.. KinderabzugRule.ShareInputs.Concat(["child.maintenance_amount"]).Distinct()];

    /// <summary>
    /// Der Unterstützungsabzug für die unterstützte Person mit dem Index <paramref name="index"/> bei der Steuerhoheit von
    /// <paramref name="owner"/>; die Zeile von <paramref name="owner"/> führt die Parameter, die die Prüfung liest.
    /// </summary>
    public static LineDraft ForSupportedPerson(LineContext owner, int index)
    {
        var profile = owner.Profile;
        var context = new SupportedPersonContext(
            profile, profile.SupportedPersons[index], Scope.SupportedPerson(index + 1), owner.Jurisdiction, TaxKind.Income, owner.Parameters);
        var draft = ForSupportedPerson(context);
        owner.Include(context);
        return draft;
    }

    /// <summary>
    /// Der Unterstützungsabzug für das Kind mit dem Index <paramref name="index"/> bei der Steuerhoheit von
    /// <paramref name="owner"/>; die Zeile von <paramref name="owner"/> führt die Parameter, die die Prüfung liest.
    /// </summary>
    public static LineDraft ForChild(LineContext owner, int index)
    {
        var profile = owner.Profile;
        var context = new ChildContext(
            profile, profile.Children[index], Scope.Child(index + 1), owner.Jurisdiction, TaxKind.Income, owner.Parameters);
        var draft = ForChild(context);
        owner.Include(context);
        return draft;
    }

    /// <summary>
    /// Der Unterstützungsabzug für eine unterstützte Person: der Betrag des Abzugs, wenn die Bedingungen erfüllt sind.
    /// «Nicht gefragt» gilt nicht als hinderlich, die Bedingung steht auf der Karte; «weiss nicht» ergibt «Bitte prüfen».
    /// </summary>
    public static LineDraft ForSupportedPerson(SupportedPersonContext context)
    {
        var person = context.Person;
        var scope = context.Scope;
        var findings = new ChildFindings();

        // Nicht für die Partnerin oder den Partner im Konkubinat (DBG Art. 35 Abs. 1 Bst. b; TaxInfo, Ziffer 5).
        var relationship = person.Relationship;
        if (relationship.ValueOrNull == SupportedRelationship.Partner)
        {
            return LineDraft.NotApplicable;
        }

        if (relationship.IsUnknown)
        {
            findings.Open("supported_person.relationship", scope);
        }

        // Gegenleistungen schliessen den Abzug beim Bund aus (KS 30, Ziffer 11); die Quellen des Kantons nennen das nicht.
        if (context.IsFederal)
        {
            switch (Conditions.Holds(person.Consideration))
            {
                case true:
                    return LineDraft.NotApplicable;
                case null:
                    findings.Open("supported_person.consideration", scope);
                    break;
            }
        }

        // Leistungen mindestens in der Höhe des Abzugs, sonst gibt es keinen, auch keinen gekürzten (StG Art. 40 Abs. 5;
        // TaxInfo, Ziffer 3).
        var amount = context.Number(Amount);
        if (!Reaches(person.Support, amount, "supported_person.support", scope, findings))
        {
            return LineDraft.NotApplicable;
        }

        var draft = LineDraft.Likely(amount, amount, null);
        bool? descendant = relationship.State switch
        {
            AnswerState.Answered => relationship.Value is SupportedRelationship.Child or SupportedRelationship.Descendant,
            AnswerState.Unknown => null,
            _ => false,
        };
        bool? relative = relationship.State switch
        {
            AnswerState.Answered => relationship.Value is SupportedRelationship.Child or SupportedRelationship.Descendant or SupportedRelationship.Parent,
            AnswerState.Unknown => null,
            _ => false,
        };

        // Kanton: Nachkommen und Eltern, die dauernd pflegebedürftig sind oder auf Kosten der Person in einem Heim oder an
        // einem Pflegeplatz leben, ohne Prüfung von Erwerbsunfähigkeit und Bedürftigkeit (StG Art. 40 Abs. 5 Satz 2; TaxInfo,
        // Ziffer 7.5).
        var cared = context.IsCanton
            ? Conditions.And(relative, Has(person.CareNeeds, CareNeeds.PermanentCare | CareNeeds.NursingHome))
            : false;
        if (cared == true)
        {
            return findings.ApplyTo(Couple(person, scope, draft));
        }

        var general = new ChildFindings();
        if (Incapable(context, general) && Needy(context, general))
        {
            findings.Add(general, message => message);
            return findings.ApplyTo(Couple(person, scope, draft));
        }

        if (!context.IsCanton)
        {
            return LineDraft.NotApplicable;
        }

        // Kanton: Mehrkosten behinderter Nachkommen; ob die Grenzen für Einkommen und Vermögen dann gelten, sagen die Quellen
        // nicht ausdrücklich (Frage 38). Hängt der Abzug nach Satz 2 von «weiss nicht» ab, bleibt die Zeile offen.
        var pending = new ChildFindings();
        var disabled = Conditions.And(descendant, Has(person.CareNeeds, CareNeeds.Disability));
        if (disabled == true)
        {
            pending.Check(DisabledDescendantMessage);
        }

        if (cared is null || disabled is null)
        {
            if (relationship.IsUnknown)
            {
                pending.Open("supported_person.relationship", scope);
            }

            if (person.CareNeeds.IsUnknown)
            {
                pending.Open("supported_person.care_needs", scope);
            }
        }

        if (pending.IsClear)
        {
            return LineDraft.NotApplicable;
        }

        findings.Add(pending, message => message);
        return findings.ApplyTo(draft);
    }

    /// <summary>
    /// Der Unterstützungsabzug für ein Kind aus der Kinderliste: für ein Kind, das im Steuerjahr volljährig wird oder volljährig
    /// ist, für das beide Eltern Beiträge an den Unterhalt leisten und der andere Elternteil den Kinderabzug hat (MB 12, Ziffern
    /// 3 und 7; KS 30, Ziffer 14.10.2), und für ein Pflegekind (TaxInfo, Ziffer 7.1; KS 30, Ziffer 10.1).
    /// </summary>
    public static LineDraft ForChild(ChildContext context)
    {
        var child = context.Child;
        var scope = context.Scope;
        var amount = context.Number(Amount);
        var draft = LineDraft.Likely(amount, amount, null);
        if (child.Relationship.ValueOrNull == ChildRelationship.Foster)
        {
            return draft.Check(FosterMessage);
        }

        // Ist das Kindesverhältnis offen, kann es ein Pflegekind sein (Plan 002, Entscheidungsprotokoll vom 2026-12-21,
        // Task 002/4.5).
        if (child.Relationship.IsUnknown)
        {
            return draft.Open("child.relationship", scope);
        }

        var share = KinderabzugRule.Share(context, new ChildFindings());
        if (share is null)
        {
            // Ist offen, wer den Kinderabzug hat, kommt für ein volljähriges Kind, dessen Eltern die Abzüge teilen, auch der
            // Unterstützungsabzug in Frage.
            ChildAllocation.Eligible(context, new ChildFindings(), out var stage);
            var sharing = child.OtherParent.IsUnknown
                || child.OtherParent.ValueOrNull is OtherParent.SeparateHousehold or OtherParent.Partner;
            return sharing && stage is not ChildStage.Minor ? draft.Check(ChildDeductionMessage) : LineDraft.NotApplicable;
        }

        if (share != 0 || !ChildAllocation.BothContribute(context))
        {
            return LineDraft.NotApplicable;
        }

        var findings = new ChildFindings();

        // Erwerbsunfähig ist ein volljähriges Kind in Erstausbildung, nicht in einer Zweitausbildung (TaxInfo, Ziffer 1).
        var education = child.Education;
        if (education.IsUnknown)
        {
            findings.Open("child.education", scope);
        }
        else if (education.IsAnswered && education.Value == Education.None)
        {
            return LineDraft.NotApplicable;
        }

        var first = child.FirstEducation;
        if (first.IsUnknown)
        {
            findings.Open("child.first_education", scope);
        }
        else if (first.IsAnswered && !first.Value)
        {
            return LineDraft.NotApplicable;
        }

        // Bedürftig: Einkommen bis zur Grenze für Alleinstehende und Reinvermögen unter der Grenze (TaxInfo, Ziffer 2).
        if (!Within(child.Income, context.Number(IncomeLimitSingle), "child.income", scope, findings)
            || !Below(child.Wealth, context.Number(WealthLimit), "child.wealth", scope, findings))
        {
            return LineDraft.NotApplicable;
        }

        // Leistungen: die Kinderalimente. Lebt das Kind bei der Person, abwechselnd bei beiden Eltern oder im Konkubinat,
        // kommen Naturalleistungen dazu, die TaxBear nicht kennt.
        var where = child.LivesWith.ValueOrNull ?? LivesWith.Me;
        var inKind = child.OtherParent.ValueOrNull == OtherParent.Partner || where is LivesWith.Me or LivesWith.Alternating;
        var paid = child.MaintenanceAmount;
        bool? reached = child.Maintenance.ValueOrNull != Maintenance.ByMe ? false
            : paid.State switch
            {
                AnswerState.Answered => amount is { } threshold && paid.Value >= threshold,
                AnswerState.Unknown => null,
                _ => true,
            };
        switch (reached)
        {
            case null:
                findings.Open("child.maintenance_amount", scope);
                break;
            case false when inKind:
                findings.Check(ChildContributionMessage);
                break;
            case false:
                return LineDraft.NotApplicable;
        }

        return findings.ApplyTo(draft);
    }

    /// <summary>Erwerbsunfähig nach TaxInfo, Ziffer 1, mit Arbeitslosen und Alleinerziehenden nach den Fragen 12 und 37.</summary>
    private static bool Incapable(SupportedPersonContext context, ChildFindings findings)
    {
        var incapacity = context.Person.Incapacity;
        switch (incapacity.State)
        {
            case AnswerState.Unknown:
                findings.Open("supported_person.incapacity", context.Scope);
                return true;
            case AnswerState.NotAsked:
                return true;
        }

        switch (incapacity.Value)
        {
            case Incapacity.None:
                return false;
            case Incapacity.Minor:
                findings.Check(MinorMessage);
                return true;
            case Incapacity.Unemployed:
                findings.Check(context.IsCanton ? UnemployedCantonMessage : FederalMessage);
                return true;
            case Incapacity.SingleParent when context.IsCanton:
                return false;
            case Incapacity.SingleParent:
                findings.Check(FederalMessage);
                return true;
            default:
                return true;
        }
    }

    /// <summary>
    /// Bedürftig: mit Sozialhilfe ja, mit Ergänzungsleistungen nein, sonst Einkommen und Reinvermögen unter den Grenzen
    /// (TaxInfo, Ziffer 2). Im Ausland gelten diese Grenzen nicht (TaxInfo, Ziffer 7.2).
    /// </summary>
    private static bool Needy(SupportedPersonContext context, ChildFindings findings)
    {
        var person = context.Person;
        var scope = context.Scope;
        var benefits = person.SocialBenefits;
        if (benefits.IsUnknown)
        {
            findings.Open("supported_person.social_benefits", scope);
            return true;
        }

        switch (benefits.ValueOrNull)
        {
            case SocialBenefits.SocialAssistance:
                return true;
            case SocialBenefits.SupplementaryBenefits:
                return false;
        }

        switch (Conditions.Holds(person.Abroad))
        {
            case true:
                findings.Check(AbroadMessage);
                return true;
            case null:
                findings.Open("supported_person.abroad", scope);
                return true;
        }

        return WithinIncome(context, findings)
            && Below(person.Wealth, context.Number(WealthLimit), "supported_person.wealth", scope, findings);
    }

    /// <summary>
    /// Einkommen bis zur Grenze nach Zivilstand, für jedes Kind der unterstützten Person erhöht um den Zuschlag, bei halbem
    /// Abzug um die Hälfte (TaxInfo, Ziffer 2). Hängt das Ergebnis vom Zivilstand, von der Zahl der Kinder oder davon ab, ob
    /// ein Zuschlag ganz oder halb zählt, bleibt die Zeile offen.
    /// </summary>
    private static bool WithinIncome(SupportedPersonContext context, ChildFindings findings)
    {
        var person = context.Person;
        var scope = context.Scope;
        var income = person.Income;
        if (!income.IsAnswered)
        {
            if (income.IsUnknown)
            {
                findings.Open("supported_person.income", scope);
            }

            return true;
        }

        if (context.Number(IncomeLimitSingle) is not { } single || context.Number(IncomeLimitMarried) is not { } married)
        {
            return false;
        }

        // Ein nicht gefragter Zivilstand ist nicht hinderlich: Es gilt jede der beiden Grenzen.
        var status = person.MaritalStatus;
        decimal[] limits = status.IsAnswered ? [status.Value == MaritalStatus.Married ? married : single] : [single, married];
        var count = person.ChildrenCount;
        if (count.IsUnknown)
        {
            if (income.Value <= limits.Min())
            {
                return true;
            }

            findings.Open("supported_person.children_count", scope);
            if (status.IsUnknown && income.Value > single)
            {
                findings.Open("supported_person.marital_status", scope);
            }

            return true;
        }

        var children = count.IsAnswered ? count.Value : 0;
        decimal surcharges = 0;
        if (children > 0)
        {
            if (context.Number(IncomePerChild) is not { } perChild)
            {
                return false;
            }

            surcharges = perChild * children;
        }

        bool Within(decimal limit, decimal part) => income.Value <= limit + (surcharges * part);
        var outcomes = limits.SelectMany(limit => new[] { Within(limit, 0.5m), Within(limit, 1) }).ToList();
        if (outcomes.TrueForAll(within => within))
        {
            return true;
        }

        if (!outcomes.Contains(true))
        {
            return false;
        }

        if (status.IsUnknown && (Within(single, 0.5m) != Within(married, 0.5m) || Within(single, 1) != Within(married, 1)))
        {
            findings.Open("supported_person.marital_status", scope);
        }

        if (Array.Exists(limits, limit => Within(limit, 0.5m) != Within(limit, 1)))
        {
            findings.Check(ChildSurchargeMessage);
        }

        return true;
    }

    /// <summary>Verheiratete unterstützte Person: ein Abzug ab dem einfachen, zwei ab dem doppelten Betrag (TaxInfo, Ziffer 3).</summary>
    private static LineDraft Couple(SupportedPersonAnswers person, Scope scope, LineDraft draft) => person.MaritalStatus.State switch
    {
        AnswerState.Unknown => draft.Open("supported_person.marital_status", scope),
        AnswerState.Answered when person.MaritalStatus.Value == MaritalStatus.Married => draft.Check(CoupleMessage),
        _ => draft,
    };

    /// <summary>Erreicht die Zahl die Schwelle? «Nicht gefragt» ja, «weiss nicht» offen; eine Schwelle ohne Wert gilt als nicht erreicht.</summary>
    private static bool Reaches(Answer<decimal> answer, decimal? threshold, string field, Scope scope, ChildFindings findings)
    {
        if (answer.IsUnknown)
        {
            findings.Open(field, scope);
            return true;
        }

        return !answer.IsAnswered || (threshold is { } limit && answer.Value >= limit);
    }

    /// <summary>Bleibt die Zahl bei der Grenze oder darunter? «Nicht gefragt» ja, «weiss nicht» offen; ohne Grenze nein.</summary>
    private static bool Within(Answer<decimal> answer, decimal? limit, string field, Scope scope, ChildFindings findings)
    {
        if (answer.IsUnknown)
        {
            findings.Open(field, scope);
            return true;
        }

        return !answer.IsAnswered || (limit is { } maximum && answer.Value <= maximum);
    }

    /// <summary>Bleibt die Zahl unter der Grenze? «Nicht gefragt» ja, «weiss nicht» offen; ohne Grenze nein.</summary>
    private static bool Below(Answer<decimal> answer, decimal? limit, string field, Scope scope, ChildFindings findings)
    {
        if (answer.IsUnknown)
        {
            findings.Open(field, scope);
            return true;
        }

        return !answer.IsAnswered || (limit is { } maximum && answer.Value < maximum);
    }

    /// <summary>Nennt die Antwort einen der Werte <paramref name="any"/>? «Nicht gefragt» ist nein, «weiss nicht» unklar.</summary>
    private static bool? Has(Answer<CareNeeds> needs, CareNeeds any) => needs.State switch
    {
        AnswerState.Answered => (needs.Value & any) != 0,
        AnswerState.Unknown => null,
        _ => false,
    };
}
