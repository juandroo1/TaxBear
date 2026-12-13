using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Familie;

/// <summary>
/// Abzug für Alleinstehende mit eigenem Haushalt und Kinder-Haushaltsabzug (abzuege.md, Abschnitte I und J;
/// Entscheidungsprotokoll vom 2026-12-12, Task 2.5), nur beim Kanton: für nicht verheiratete Personen, die allein, mit
/// eigenen Kindern oder mit unterstützten Personen einen Haushalt führen, dazu je eigenes Kind der Kinder-Haushaltsabzug
/// nach MB 12, Ziffern 9 und 14 (Frage 17), auch für ein unterstütztes eigenes Kind im Haushalt (Entscheidungsprotokoll vom
/// 2026-12-13, Task 2.8). Ist er bei einem Kind unklar, zeigt die Zeile «Bitte prüfen» ohne Beträge.
/// </summary>
internal sealed class AlleinstehendeRule : HouseholdRule
{
    private const string Amount = "alleinstehende.betrag";
    private const string PerChild = "alleinstehende.zuschlag_kind";
    private const string SeparateHomesMessage = "bitte_pruefen_getrennte_wohnsitze";
    private const string SharingMessage = "bitte_pruefen_kinder_haushaltsabzug_aufteilung";
    private const string AdultMessage = "bitte_pruefen_kinder_haushaltsabzug_volljaehrig";
    private const string AlternatingMessage = "bitte_pruefen_kinder_haushaltsabzug_abwechselnd";
    private const string GuideAgeMessage = "bitte_pruefen_kinder_haushaltsabzug_richtalter";
    private const string SupportMessage = "bitte_pruefen_kinder_haushaltsabzug_unterstuetzung";

    public override string Id => "alleinstehende";

    public override IReadOnlyCollection<string> InputFields { get; } =
    [
        .. new[]
        {
            "household.marital_status",
            "household.living_arrangement",
            "household.children",
            "child.relationship",
            "child.other_parent",
            "child.custody",
            "child.lives_with",
            "child.maintenance",
            "supported_person.lives_with_me",
        }.Concat(ChildAllocation.EligibilityFields).Concat(SupportDeduction.SupportedPersonFields).Distinct(),
    ];

    /// <summary>
    /// Dazu die Parameter, mit denen die Regel prüft, ob der Kinderabzug oder der Unterstützungsabzug des Kantons für ein Kind
    /// zulässig ist; sie stehen deshalb auch beim Abzug für Alleinstehende im Katalog (Entscheidungsprotokoll vom 2026-12-13,
    /// Tasks 2.5 und 2.8).
    /// </summary>
    public override IReadOnlyCollection<ParameterRef> Parameters { get; } =
    [
        new(JurisdictionId.Be, Amount),
        new(JurisdictionId.Be, PerChild),
        new(JurisdictionId.Be, ChildAllocation.MajorityAge),
        new(JurisdictionId.Be, ChildAllocation.IncomeLimit),
        new(JurisdictionId.Be, ChildAllocation.WealthLimit),
        new(JurisdictionId.Be, ChildAllocation.GuideAge),
        .. SupportDeduction.Keys.Select(key => new ParameterRef(JurisdictionId.Be, key)),
    ];

    protected override LineDraft Evaluate(HouseholdContext household)
    {
        var profile = household.Profile;
        var maritalStatus = profile.MaritalStatus;
        bool? unmarried = maritalStatus.State switch
        {
            AnswerState.Answered => maritalStatus.Value != MaritalStatus.Married,
            AnswerState.Unknown => null,
            _ => false,
        };
        var alone = Conditions.And(unmarried, Conditions.Is(profile.LivingArrangement, LivingArrangement.Alone));
        var marriedApart = Conditions.And(
            Conditions.Is(maritalStatus, MaritalStatus.Married),
            Conditions.Is(profile.LivingArrangement, LivingArrangement.SeparateHouseholds));

        // Verheiratet mit je eigenem Haushalt: Wer den Abzug erhält, hängt davon ab, wer einen selbständigen Haushalt im
        // Kanton Bern führt (TaxInfo «Abzug für Alleinstehende mit eigenem Haushalt», Ziffer 3).
        if (marriedApart == true)
        {
            return LineDraft.Likely(null, null, null).Check(SeparateHomesMessage);
        }

        if (Conditions.Or(alone, marriedApart) == false)
        {
            return LineDraft.NotApplicable;
        }

        var draft = alone == false ? LineDraft.Likely(null, null, null) : WithChildren(household);
        draft = maritalStatus.IsUnknown ? draft.Open("household.marital_status", Scope.Household) : draft;
        return profile.LivingArrangement.IsUnknown ? draft.Open("household.living_arrangement", Scope.Household) : draft;
    }

    private static LineDraft WithChildren(HouseholdContext household)
    {
        var amount = household.Number(Amount);
        var findings = new ChildFindings();
        decimal children = 0;
        var halves = false;
        var unclear = false;
        for (var index = 0; index < household.Profile.Children.Count; index++)
        {
            var share = ChildShare(household, index, findings);
            unclear |= share is null;
            children += share ?? 0;
            halves |= share == 0.5m;
        }

        for (var index = 0; index < household.Profile.SupportedPersons.Count; index++)
        {
            var share = SupportedChildShare(household, index, findings);
            unclear |= share is null;
            children += share ?? 0;
        }

        if (unclear)
        {
            return findings.ApplyTo(LineDraft.Likely(null, null, null));
        }

        if (children == 0)
        {
            return LineDraft.Likely(amount, amount, null);
        }

        var perChild = household.Number(PerChild);
        var total = amount + (perChild * children);
        return LineDraft.Likely(total, total, Values.Calculation(
            halves ? "mit_kindern_abwechselnd" : "mit_kindern",
            Values.Chf("betrag", amount),
            Values.Chf("zuschlag", perChild),
            Values.Chf("abzug", total)));
    }

    /// <summary>
    /// Anteil am Kinder-Haushaltsabzug für ein Kind: 1, 1/2 oder 0; <c>null</c>, wenn er unklar ist. Es muss ein eigenes Kind
    /// sein, für das der Kinderabzug zulässig ist (StG Art. 40 Abs. 3 Bst. c); den Unterstützungsabzug für Kinder der
    /// Kinderliste nennt <see cref="HouseholdShare"/> bei «Bitte prüfen».
    /// </summary>
    private static decimal? ChildShare(HouseholdContext household, int index, ChildFindings findings)
    {
        var profile = household.Profile;
        var child = profile.Children[index];
        var scope = Scope.Child(index + 1);
        if (child.Relationship.IsUnknown)
        {
            findings.Open("child.relationship", scope);
            return null;
        }

        if (child.Relationship.IsAnswered && child.Relationship.Value != ChildRelationship.Own)
        {
            return 0;
        }

        // Ob der Kinderabzug zulässig ist, folgt aus den Bedingungen des Kantons; die Zeile führt die Parameter, die die
        // Prüfung liest (Entscheidungsprotokoll vom 2026-12-13, Task 2.5).
        var kinderabzug = new ChildContext(profile, child, scope, JurisdictionId.Be, TaxKind.Income, household.Parameters);
        var eligibility = new ChildFindings();
        var eligible = ChildAllocation.Eligible(kinderabzug, eligibility, out var stage);
        household.Include(kinderabzug);
        if (!eligible)
        {
            return 0;
        }

        var own = new ChildFindings();
        var share = stage is { } known ? HouseholdShare(child, scope, known, own) : null;
        if (share == 0)
        {
            return 0;
        }

        findings.Add(eligibility, check => check == ChildAllocation.GuideAgeMessage
            ? GuideAgeMessage
            : throw new InvalidOperationException($"Unerwarteter Text {check} beim Kinderabzug des Kantons."));
        findings.Add(own, check => check);
        return eligibility.IsClear && own.IsClear ? share : null;
    }

    /// <summary>
    /// Wer den Kinder-Haushaltsabzug erhält (MB 12, Ziffer 14; Frage 17): der Elternteil, bei dem das Kind lebt; für ein
    /// minderjähriges Kind mit Kinderalimenten der Elternteil, der sie versteuert; lebt es abwechselnd bei beiden Eltern mit
    /// gemeinsamer elterlicher Sorge ohne Kinderalimente, jeder die Hälfte. Wo TaxInfo abweicht oder MB 12 den Fall nicht
    /// nennt, «Bitte prüfen».
    /// </summary>
    private static decimal? HouseholdShare(ChildAnswers child, Scope scope, ChildStage stage, ChildFindings findings)
    {
        if (child.OtherParent.IsUnknown)
        {
            findings.Open("child.other_parent", scope);
            return null;
        }

        if (child.LivesWith.IsUnknown)
        {
            findings.Open("child.lives_with", scope);
            return null;
        }

        var where = child.LivesWith.IsAnswered ? child.LivesWith.Value : LivesWith.Me;
        var sharing = child.OtherParent.IsAnswered && child.OtherParent.Value is OtherParent.Partner or OtherParent.SeparateHousehold;
        if (!sharing)
        {
            return where switch
            {
                LivesWith.Me => 1,
                LivesWith.Alternating => Check(findings, AlternatingMessage),
                _ => 0,
            };
        }

        if (child.Maintenance.IsUnknown)
        {
            findings.Open("child.maintenance", scope);
            return null;
        }

        var maintenance = child.Maintenance.ValueOrNull ?? Maintenance.None;
        var alimony = maintenance is Maintenance.ByMe or Maintenance.ToMe;
        if (stage == ChildStage.Minor)
        {
            if (alimony)
            {
                return maintenance == Maintenance.ToMe && where is LivesWith.Me or LivesWith.Alternating ? 1 : 0;
            }

            if (child.Custody.IsUnknown)
            {
                findings.Open("child.custody", scope);
                return null;
            }

            // Gemeinsame elterliche Sorge ohne Kinderalimente: TaxInfo gibt jedem Elternteil die Hälfte (Frage 17).
            if (!child.Custody.IsAnswered || child.Custody.Value == Custody.Joint)
            {
                return where switch
                {
                    LivesWith.Alternating => 0.5m,
                    LivesWith.Elsewhere => 0,
                    _ => Check(findings, SharingMessage),
                };
            }

            return where switch
            {
                LivesWith.Me => 1,
                LivesWith.Alternating => Check(findings, AlternatingMessage),
                _ => 0,
            };
        }

        // Jahr der Volljährigkeit und volljährige Kinder in Erstausbildung: MB 12 nennt den Abzug nur mit Kinderalimenten.
        if (!alimony)
        {
            return where is LivesWith.Me or LivesWith.Alternating ? Check(findings, AdultMessage) : 0;
        }

        if (where == LivesWith.Alternating)
        {
            return Check(findings, AlternatingMessage);
        }

        // Leisten beide Eltern Beiträge an den Unterhalt, hat der eine den Kinder- und der andere allenfalls den
        // Unterstützungsabzug; dann gibt TaxInfo jedem die Hälfte (Frage 17).
        var (mine, other) = ChildAllocation.Contributions(maintenance, where, cohabiting: false);
        if (stage == ChildStage.Adult && mine && other)
        {
            return Check(findings, SharingMessage);
        }

        return where == LivesWith.Me ? 1 : 0;
    }

    /// <summary>
    /// Kinder-Haushaltsabzug für ein eigenes Kind unter den unterstützten Personen, das bei der Person lebt und für das der
    /// Unterstützungsabzug des Kantons gilt (StG Art. 40 Abs. 3 Bst. c): 1 oder 0; <c>null</c>, wenn er offen ist.
    /// </summary>
    private static decimal? SupportedChildShare(HouseholdContext household, int index, ChildFindings findings)
    {
        var person = household.Profile.SupportedPersons[index];
        var scope = Scope.SupportedPerson(index + 1);
        bool? child = person.Relationship.State switch
        {
            AnswerState.Answered => person.Relationship.Value == SupportedRelationship.Child,
            AnswerState.Unknown => null,
            _ => false,
        };
        var withMe = Conditions.Holds(person.LivesWithMe);
        if (Conditions.And(child, withMe) == false)
        {
            return 0;
        }

        var support = SupportDeduction.ForSupportedPerson(household, index);
        if (!support.Applies)
        {
            return 0;
        }

        if (child is null || withMe is null)
        {
            if (child is null)
            {
                findings.Open("supported_person.relationship", scope);
            }

            if (withMe is null)
            {
                findings.Open("supported_person.lives_with_me", scope);
            }

            return null;
        }

        return support.Status == Applicability.NeedsCheck ? Check(findings, SupportMessage) : 1;
    }

    private static decimal? Check(ChildFindings findings, string message)
    {
        findings.Check(message);
        return null;
    }
}
