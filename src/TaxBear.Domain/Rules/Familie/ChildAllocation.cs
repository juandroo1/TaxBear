using TaxBear.Domain.Answers;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>Altersstufe eines Kindes am Ende des Steuerjahres.</summary>
internal enum ChildStage
{
    Minor,

    /// <summary>Das Kind wird im Steuerjahr volljährig.</summary>
    MajorityYear,

    Adult,
}

/// <summary>Offene Antworten und Texte für «Bitte prüfen», die eine Zuordnung sammelt.</summary>
internal sealed class ChildFindings
{
    private readonly List<OpenAnswer> openAnswers = [];
    private readonly List<string> checks = [];

    public IReadOnlyList<OpenAnswer> OpenAnswers => openAnswers;

    /// <summary>Schlüssel der Texte in <c>messages</c> des Abzugs.</summary>
    public IReadOnlyList<string> Checks => checks;

    public bool IsClear => openAnswers.Count == 0 && checks.Count == 0;

    public void Open(string field, Scope scope)
    {
        var answer = new OpenAnswer(field, scope);
        if (!openAnswers.Contains(answer))
        {
            openAnswers.Add(answer);
        }
    }

    public void Check(string message)
    {
        if (!checks.Contains(message))
        {
            checks.Add(message);
        }
    }

    /// <summary>Übernimmt die Funde einer anderen Zuordnung, die Texte über <paramref name="message"/> umbenannt.</summary>
    public void Add(ChildFindings other, Func<string, string> message)
    {
        foreach (var answer in other.openAnswers)
        {
            Open(answer.Field, answer.Scope);
        }

        foreach (var check in other.checks)
        {
            Check(message(check));
        }
    }

    /// <summary>
    /// Hängt die Funde an die Zeile an. Den abziehbaren Betrag behält sie nur mit <paramref name="keepDeductible"/>, wo er
    /// nicht von den Funden abhängt (K3).
    /// </summary>
    public LineDraft ApplyTo(LineDraft draft, bool keepDeductible = false)
    {
        draft = openAnswers.Aggregate(draft, (current, answer) => current.Open(answer.Field, answer.Scope, keepDeductible));
        return checks.Aggregate(draft, (current, check) => current.Check(check, keepDeductible));
    }
}

/// <summary>
/// Zuordnung des Kinderabzugs (abzuege.md, Abschnitt I; Entscheidungsprotokoll vom 2026-12-12, Task 2.5): ob es ihn für
/// ein Kind gibt und welchen Anteil die steuerpflichtige Person bzw. das Ehepaar erhält. Wo die Quellen für die Antworten
/// nichts festlegen, sammelt sie Texte für «Bitte prüfen»; die Schlüssel sind die des Eintrags <c>kinderabzug</c>.
/// </summary>
internal static class ChildAllocation
{
    public const string MajorityAge = "kinder.volljaehrigkeit_alter";
    public const string IncomeLimit = "kinderabzug.volljaehrig_einkommen_grenze";
    public const string WealthLimit = "kinderabzug.volljaehrig_vermoegen_grenze";
    public const string GuideAge = "kinderabzug.richtalter_erstausbildung";

    public const string GuideAgeMessage = "bitte_pruefen_richtalter";

    /// <summary>Eingaben, aus denen <see cref="Eligible"/> liest.</summary>
    public static IReadOnlyCollection<string> EligibilityFields { get; } =
    [
        "household.children",
        "child.birth_year",
        "child.education",
        "child.first_education",
        "child.income",
        "child.wealth",
    ];

    /// <summary>Eingaben, aus denen <see cref="Share"/> liest.</summary>
    public static IReadOnlyCollection<string> ShareFields { get; } =
    [
        "household.children",
        "household.persons",
        "household.partner_situation",
        "person.employment",
        "person.replacement_income",
        "child.other_parent",
        "child.custody",
        "child.lives_with",
        "child.maintenance",
        "child.kesb_approved",
        "child.higher_net_income",
        "child.higher_contributions",
    ];

    /// <summary>
    /// Gibt es den Kinderabzug für dieses Kind, gleich welcher Elternteil ihn erhält? Nein bei einem volljährigen Kind ohne
    /// Erstausbildung oder über den Grenzen für Einkommen und Vermögen; im Jahr der Volljährigkeit beim Bund nur in
    /// Ausbildung. <paramref name="stage"/> ist <c>null</c>, wenn das Geburtsjahr «weiss nicht» ist.
    /// </summary>
    public static bool Eligible(ChildContext context, ChildFindings findings, out ChildStage? stage)
    {
        stage = null;
        var child = context.Child;
        var scope = context.Scope;
        if (context.Number(MajorityAge) is not { } majority)
        {
            return false;
        }

        // «Nicht gefragt» gilt als minderjährig (Entscheidungsprotokoll vom 2026-12-12, Zuordnung, Einzelheiten 1).
        var age = child.AgeIn(context.TaxYear);
        if (age.IsUnknown)
        {
            findings.Open("child.birth_year", scope);
            return true;
        }

        stage = !age.IsAnswered || age.Value < majority ? ChildStage.Minor
            : age.Value == majority ? ChildStage.MajorityYear
            : ChildStage.Adult;

        switch (stage)
        {
            case ChildStage.Minor:
                return true;

            // Im Jahr der Volljährigkeit ohne die Grenzen für volljährige Kinder; beim Bund nur in Ausbildung (KS 30,
            // Ziffer 10.2).
            case ChildStage.MajorityYear:
                return context.IsCanton || InEducation(child, scope, findings);
        }

        if (!InEducation(child, scope, findings))
        {
            return false;
        }

        // Erstausbildung: beim Kanton Voraussetzung, beim Bund mit sachlichen Gründen auch eine Zweitausbildung.
        switch (Conditions.Holds(child.FirstEducation))
        {
            case null:
                findings.Open("child.first_education", scope);
                break;
            case false when context.IsCanton:
                return false;
            case false:
                findings.Check("bitte_pruefen_zweitausbildung_bund");
                break;
        }

        if (context.IsCanton)
        {
            if (context.Number(GuideAge) is not { } guideAge)
            {
                return false;
            }

            if (age.Value >= guideAge)
            {
                findings.Check(GuideAgeMessage);
            }
        }

        if (context.Number(IncomeLimit) is not { } incomeLimit || context.Number(WealthLimit) is not { } wealthLimit)
        {
            return false;
        }

        if ((child.Income.IsAnswered && child.Income.Value > incomeLimit) || (child.Wealth.IsAnswered && child.Wealth.Value >= wealthLimit))
        {
            return false;
        }

        if (child.Income.IsUnknown)
        {
            findings.Open("child.income", scope);
        }

        if (child.Wealth.IsUnknown)
        {
            findings.Open("child.wealth", scope);
        }

        return true;
    }

    /// <summary>
    /// Anteil der steuerpflichtigen Person bzw. des Ehepaars am Kinderabzug: 1, 1/2 oder 0; <c>null</c>, wenn er offen ist.
    /// </summary>
    public static decimal? Share(ChildContext context, ChildStage stage, ChildFindings findings)
    {
        var child = context.Child;
        var scope = context.Scope;

        // Gemeinsam veranlagte Eltern und Eltern ohne anderen Elternteil, mit dem sie den Abzug teilen, erhalten ihn ganz.
        var otherParent = child.OtherParent;
        if (otherParent.IsUnknown)
        {
            findings.Open("child.other_parent", scope);
            return null;
        }

        if (!otherParent.IsAnswered || otherParent.Value is OtherParent.Spouse or OtherParent.None)
        {
            return 1;
        }

        var cohabiting = otherParent.Value == OtherParent.Partner;
        var maintenance = child.Maintenance;
        if (maintenance.IsUnknown)
        {
            findings.Open("child.maintenance", scope);
            return null;
        }

        var alimony = maintenance.ValueOrNull is Maintenance.ByMe or Maintenance.ToMe;

        // Im Konkubinat behandeln die Quellen des Kantons Kinderalimente für ein minderjähriges Kind nur mit einer von der
        // KESB genehmigten Unterhaltsvereinbarung als Kinderalimente; das KS 30 nennt das für den Bund nicht (Frage 12).
        if (alimony && cohabiting && stage != ChildStage.Adult)
        {
            switch (Conditions.Holds(child.KesbApproved))
            {
                case null:
                    findings.Open("child.kesb_approved", scope);
                    return null;
                case false when context.IsFederal:
                    findings.Check("bitte_pruefen_konkubinat_kesb_bund");
                    return null;
                case false:
                    alimony = false;
                    break;
            }
        }

        return stage switch
        {
            ChildStage.Minor => Minor(context, cohabiting, alimony, findings),
            ChildStage.MajorityYear when alimony => Check(findings, "bitte_pruefen_jahr_volljaehrigkeit"),
            _ when !alimony => WithoutAlimony(context, cohabiting, findings),
            _ => AdultWithAlimony(context, cohabiting, findings),
        };
    }

    private static decimal? Minor(ChildContext context, bool cohabiting, bool alimony, ChildFindings findings)
    {
        var child = context.Child;
        var scope = context.Scope;

        // Mit Kinderalimenten hat den Kinderabzug, wer sie versteuert; wer sie abzieht, hat ihn nicht.
        if (alimony)
        {
            return child.Maintenance.Value == Maintenance.ToMe ? 1 : 0;
        }

        var custody = child.Custody;
        if (custody.IsUnknown)
        {
            findings.Open("child.custody", scope);
            return null;
        }

        // Ohne Kinderalimente: bei gemeinsamer elterlicher Sorge je die Hälfte, bei alleiniger der Elternteil mit der Sorge.
        var mine = !custody.IsAnswered || custody.Value != Custody.OtherParent;
        if (!custody.IsAnswered || custody.Value == Custody.Joint)
        {
            return cohabiting ? BothEarn(context, findings) : 0.5m;
        }

        if (cohabiting)
        {
            return mine ? 1 : context.IsCanton ? 0 : Fairness(context, findings);
        }

        // In getrennten Haushalten gibt die Tabelle in MB 12, Ziffer 14.1, den Abzug dem Elternteil, bei dem das Kind lebt
        // (Frage 23).
        var lives = child.LivesWith;
        if (lives.IsUnknown)
        {
            findings.Open("child.lives_with", scope);
            return null;
        }

        return (lives.IsAnswered ? lives.Value : LivesWith.Me) switch
        {
            LivesWith.Elsewhere => Check(findings, "bitte_pruefen_wohnort_anderswo"),
            LivesWith.Me when mine => 1,
            LivesWith.OtherParent when !mine => 0,
            _ => Check(findings, "bitte_pruefen_sorge_wohnort"),
        };
    }

    /// <summary>
    /// Konkubinat, gemeinsame elterliche Sorge, keine Kinderalimente: je die Hälfte, wenn beide Eltern ein Erwerbs- oder
    /// Ersatzeinkommen haben; hat nur einer ein steuerbares Einkommen, erhält dieser den ganzen Abzug (MB 12, Ziffer 3).
    /// </summary>
    private static decimal? BothEarn(ChildContext context, ChildFindings findings)
    {
        var profile = context.Profile;
        var person = profile.Persons.Count > 0 ? profile.Persons[0] : null;
        var me = person is null ? false : EarnedIncome.Earns(person);
        var partner = PartnerEarns(profile.PartnerSituation);
        switch (Conditions.And(me, partner))
        {
            case true:
                return 0.5m;
            case false:
                return Check(findings, "bitte_pruefen_konkubinat_einkommen");
        }

        if (me is null && person is not null)
        {
            if (person.Employment.IsUnknown)
            {
                findings.Open("person.employment", Scope.Person(1));
            }

            if (person.ReplacementIncome.IsUnknown)
            {
                findings.Open("person.replacement_income", Scope.Person(1));
            }
        }

        if (partner is null)
        {
            findings.Open("household.partner_situation", Scope.Household);
        }

        return null;
    }

    /// <summary>
    /// Bund, Konkubinat, nur der andere Elternteil hat die elterliche Sorge, keine Kinderalimente: Hat er keine Einkünfte,
    /// kann der Bund die Abzüge aus Billigkeitsgründen dem anderen Elternteil gewähren (KS 30, Ziffer 14.6.2).
    /// </summary>
    private static decimal? Fairness(ChildContext context, ChildFindings findings)
    {
        var situation = context.Profile.PartnerSituation;
        if (situation.IsUnknown)
        {
            findings.Open("household.partner_situation", Scope.Household);
            return null;
        }

        return situation.IsAnswered && (situation.Value & (PartnerSituation.Employed | PartnerSituation.Unemployed)) == 0
            ? Check(findings, "bitte_pruefen_billigkeit_bund")
            : 0;
    }

    /// <summary>
    /// Jahr der Volljährigkeit oder volljährig, keine Kinderalimente: in getrennten Haushalten der Elternteil, bei dem das Kind
    /// lebt bzw. gemeldet ist; im gemeinsamen Haushalt der Elternteil mit dem höheren Reineinkommen.
    /// </summary>
    private static decimal? WithoutAlimony(ChildContext context, bool cohabiting, ChildFindings findings)
    {
        var child = context.Child;
        if (child.LivesWith.IsUnknown)
        {
            findings.Open("child.lives_with", context.Scope);
            return null;
        }

        var where = child.LivesWith.IsAnswered ? child.LivesWith.Value : LivesWith.Me;
        if (where == LivesWith.Elsewhere)
        {
            return Check(findings, "bitte_pruefen_wohnort_anderswo");
        }

        if (cohabiting)
        {
            return HigherNetIncome(context, findings);
        }

        return where switch
        {
            LivesWith.Me => 1,
            LivesWith.OtherParent => 0,
            _ => Check(findings, "bitte_pruefen_wohnort_abwechselnd"),
        };
    }

    /// <summary>
    /// Volljährig, Kinderalimente: Beiträge an den Unterhalt leistet, wer Kinderalimente zahlt oder bei wem das Kind lebt.
    /// Leisten beide, hat den Kinderabzug der Elternteil mit den höheren Beiträgen, vermutungsweise derjenige mit dem
    /// höheren Reineinkommen (MB 12, Ziffern 3 und 14.3).
    /// </summary>
    private static decimal? AdultWithAlimony(ChildContext context, bool cohabiting, ChildFindings findings)
    {
        var child = context.Child;
        if (child.LivesWith.IsUnknown)
        {
            findings.Open("child.lives_with", context.Scope);
            return null;
        }

        var where = child.LivesWith.IsAnswered ? child.LivesWith.Value : LivesWith.Me;
        var (mine, other) = Contributions(child.Maintenance.Value, where, cohabiting);
        if (!(mine && other))
        {
            return mine ? 1 : 0;
        }

        return child.HigherContributions.State switch
        {
            AnswerState.Answered => child.HigherContributions.Value ? 1 : 0,
            AnswerState.Unknown => Open(findings, "child.higher_contributions", context.Scope),
            _ => HigherNetIncome(context, findings),
        };
    }

    /// <summary>
    /// Leisten für ein Kind, das im Steuerjahr volljährig wird oder volljährig ist, beide Eltern Unterhaltsleistungen? Dann
    /// hat vielleicht der eine den Kinder- und der andere den Unterstützungsabzug (StG Art. 40 Abs. 9; KS 30, Ziffer
    /// 14.10.2). Nur für ein Kind, für das es den Kinderabzug gibt, mit einem anderen Elternteil, mit dem die Person die
    /// Abzüge teilt, und mit bekannten Antworten; sonst ist der Kinderabzug schon offen.
    /// </summary>
    public static bool BothContribute(ChildContext context)
    {
        var child = context.Child;
        if (!Eligible(context, new ChildFindings(), out var stage)
            || stage is not (ChildStage.MajorityYear or ChildStage.Adult)
            || child.OtherParent.ValueOrNull is not (OtherParent.SeparateHousehold or OtherParent.Partner)
            || child.Maintenance.IsUnknown
            || child.LivesWith.IsUnknown)
        {
            return false;
        }

        var maintenance = child.Maintenance.ValueOrNull ?? Maintenance.None;
        var where = child.LivesWith.ValueOrNull ?? LivesWith.Me;
        var (mine, other) = Contributions(maintenance, where, child.OtherParent.Value == OtherParent.Partner);
        return mine && other;
    }

    /// <summary>Wer leistet Beiträge an den Unterhalt eines volljährigen Kindes: Kinderalimente oder Naturalleistungen?</summary>
    public static (bool Mine, bool Other) Contributions(Maintenance maintenance, LivesWith where, bool cohabiting) => where switch
    {
        LivesWith.Elsewhere => (maintenance == Maintenance.ByMe, maintenance == Maintenance.ToMe),
        _ when cohabiting => (true, true),
        _ => (
            maintenance == Maintenance.ByMe || where is LivesWith.Me or LivesWith.Alternating,
            maintenance == Maintenance.ToMe || where is LivesWith.OtherParent or LivesWith.Alternating),
    };

    private static decimal? HigherNetIncome(ChildContext context, ChildFindings findings) =>
        Conditions.Holds(context.Child.HigherNetIncome) switch
        {
            true => 1,
            false => 0,
            null => Open(findings, "child.higher_net_income", context.Scope),
        };

    /// <summary>Hat die Partnerin oder der Partner im Konkubinat ein Erwerbs- oder Ersatzeinkommen?</summary>
    private static bool? PartnerEarns(Answer<PartnerSituation> situation) => situation.State switch
    {
        AnswerState.Answered => (situation.Value & (PartnerSituation.Employed | PartnerSituation.Unemployed)) != 0,
        AnswerState.Unknown => null,
        _ => false,
    };

    private static bool InEducation(ChildAnswers child, Scope scope, ChildFindings findings)
    {
        if (child.Education.IsUnknown)
        {
            findings.Open("child.education", scope);
            return true;
        }

        return child.Education.IsAnswered && child.Education.Value != Education.None;
    }

    private static decimal? Check(ChildFindings findings, string message)
    {
        findings.Check(message);
        return null;
    }

    private static decimal? Open(ChildFindings findings, string field, Scope scope)
    {
        findings.Open(field, scope);
        return null;
    }
}
