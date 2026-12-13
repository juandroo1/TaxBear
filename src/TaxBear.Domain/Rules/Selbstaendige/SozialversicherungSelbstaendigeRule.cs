using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Rules.Selbstaendige;

/// <summary>
/// Hinweis zu den Sozialversicherungsbeiträgen der Inhaberin oder des Inhabers (abzuege.md, Abschnitt L; Entscheidungsprotokoll
/// vom 2026-12-13, Task 2.10): je Person, ohne Beträge, weil TaxBear die Beiträge nicht berechnet. Nur beim Einzelunternehmen
/// ausserhalb der Land- und Forstwirtschaft, weil die Wegleitung die Beiträge nur dort nennt (Formular 9; WL 2025, S. 47).
/// Gesellschafterinnen und Gesellschafter erhalten den Hinweis der Checkliste, Landwirtinnen und Landwirte nur einen Hinweis
/// auf die Wegleitung.
/// </summary>
internal sealed class SozialversicherungSelbstaendigeRule : PersonRule
{
    public override string Id => "sozialversicherung-selbstaendige";

    public override IReadOnlyCollection<string> InputFields { get; } = SelfEmployment.Fields;

    public override IReadOnlyCollection<ParameterRef> Parameters { get; } = [];

    protected override LineDraft Evaluate(PersonContext context)
    {
        var work = SelfEmployment.Of(context.Person);
        return work.SoleProprietorship switch
        {
            false => LineDraft.NotApplicable,
            true => LineDraft.Likely(null, null, null),
            null => work.OpenAnswers(LineDraft.Likely(null, null, null), context.Scope),
        };
    }
}
