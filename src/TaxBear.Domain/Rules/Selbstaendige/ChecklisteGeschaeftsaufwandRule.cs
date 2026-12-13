using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Selbstaendige;

/// <summary>
/// Checkliste Geschäftsaufwand (abzuege.md, Abschnitt L; Entscheidungsprotokoll vom 2026-12-13, Task 2.10): je Person, ohne
/// Beträge (spec.md, AK-3.5); Selbständige sehen immer alle Posten. Bei einer Personengesellschaft oder in der Land- und
/// Forstwirtschaft gilt nur ein Hinweis, als «Bitte prüfen» mit dem Text dazu; die Auswertung zeigt dann nur den Text, ohne
/// die Posten (Task 4.1). Die vier Parameter der Checkliste nennen nur die Texte.
/// </summary>
internal sealed class ChecklisteGeschaeftsaufwandRule : PersonRule
{
    public override string Id => "checkliste-geschaeftsaufwand";

    public override IReadOnlyCollection<string> InputFields { get; } = SelfEmployment.Fields;

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var work = SelfEmployment.Of(context.Person);
        if (work.Active == false)
        {
            return LineDraft.NotApplicable;
        }

        // Die Gesellschaft füllt eine eigene Steuererklärung aus (WL 2025, S. 34); Formular 10 gehört nicht zu Version 1.
        var draft = LineDraft.Likely(null, null, null);
        if (work.Partnership == true)
        {
            draft = draft.Check("hinweis_personengesellschaft");
        }

        if (work.Agriculture == true)
        {
            draft = draft.Check("hinweis_land_forstwirtschaft");
        }

        return work.OpenAnswers(draft, context.Scope);
    }
}
