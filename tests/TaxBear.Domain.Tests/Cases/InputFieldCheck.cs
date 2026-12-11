using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;
using TaxBear.Domain.Rules;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>
/// Liest eine Regel nur ihre <see cref="IDeductionRule.InputFields"/>? Verglichen wird die Auswertung mit allen Antworten
/// mit der Auswertung, bei der alle anderen Felder «nicht gefragt» sind (Entscheidungsprotokoll vom 2026-12-11). Listen
/// bleiben, wenn die Regel die Liste oder ein Feld ihrer Einträge liest; berechnete Felder bringen die Felder mit, aus
/// denen sie entstehen. Die Prüfung ist so gut wie die Fallbeispiele.
/// </summary>
internal static class InputFieldCheck
{
    public static IReadOnlyList<string> Check(IDeductionRule rule, IEnumerable<(string Name, TaxpayerProfile Profile)> profiles, TaxYearParameters parameters)
    {
        var failures = new List<string>();
        foreach (var (name, profile) in profiles)
        {
            var full = LineText.Describe(rule.Evaluate(profile, parameters));
            var reduced = LineText.Describe(rule.Evaluate(Reduce(profile, rule.InputFields), parameters));
            if (full != reduced)
            {
                failures.Add($"{name}, {rule.Id}: Die Regel liest Felder ausserhalb von InputFields. Mit allen Antworten: {full}. Nur mit InputFields: {reduced}.");
            }
        }

        return failures;
    }

    /// <summary>Das Profil nur mit diesen Feldern; alle anderen sind «nicht gefragt», nicht benötigte Listen leer.</summary>
    public static TaxpayerProfile Reduce(TaxpayerProfile profile, IReadOnlyCollection<string> inputFields)
    {
        var keep = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in inputFields)
        {
            Add(path);
        }

        return (TaxpayerProfile)ReduceEntity(ScopeKind.Household, profile, keep);

        void Add(string path)
        {
            if (keep.Add(path) && AnswerModel.Find(path) is { IsDerived: true } derived)
            {
                foreach (var source in derived.DependsOn)
                {
                    Add(source);
                }
            }
        }
    }

    private static object ReduceEntity(ScopeKind kind, object entity, HashSet<string> keep)
    {
        var result = AnswerModel.Create(kind);
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived))
        {
            if (field.Kind == FieldKind.List)
            {
                var itemKind = field.ItemKind!.Value;
                if (keep.Contains(field.Path) || Needs(itemKind, keep))
                {
                    var items = field.Read(entity, taxYear: 0).AsItems().Select(item => ReduceEntity(itemKind, item, keep)).ToList();
                    result = field.Write(result, FieldValue.Items(items));
                }
            }
            else if (keep.Contains(field.Path))
            {
                result = field.Write(result, field.Read(entity, taxYear: 0));
            }
        }

        return result;
    }

    /// <summary>Liest die Regel ein Feld dieser Einträge, auch in Listen darunter?</summary>
    private static bool Needs(ScopeKind kind, HashSet<string> keep) =>
        AnswerModel.FieldsOf(kind).Any(field => keep.Contains(field.Path) || (field.ItemKind is { } inner && Needs(inner, keep)));
}
