namespace TaxBear.Domain.Answers;

/// <summary>
/// Liest und setzt Antworten im Haushalt oder in einem Eintrag, ohne das Profil zu verändern: für den Fragebogen
/// (Task 3.2) und den Durchgang durch die Fragen (<see cref="Questionnaire.QuestionFlow"/>).
/// </summary>
public static class ProfileEdits
{
    /// <summary>Die Antwort auf ein Feld; «nicht gefragt», wenn es den Eintrag nicht gibt.</summary>
    /// <param name="taxYear">Steuerjahr für berechnete Felder wie das Alter.</param>
    public static FieldValue Get(TaxpayerProfile profile, Scope scope, FieldDefinition field, int taxYear)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(field);
        CheckOwner(scope, field);

        return AnswerModel.Entity(profile, scope) is { } entity ? field.Read(entity, taxYear) : FieldValue.NotAsked;
    }

    /// <summary>
    /// Setzt die Antwort auf ein Feld. Fehlt der Eintrag, kommen leere Einträge dazu, bis es ihn gibt. Eine Liste setzt so
    /// ihre Einträge; die Zahl der Einträge ändert <see cref="Resize"/>.
    /// </summary>
    public static TaxpayerProfile Set(TaxpayerProfile profile, Scope scope, FieldDefinition field, FieldValue value)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(field);
        CheckOwner(scope, field);

        if (scope.Kind == ScopeKind.Household)
        {
            return (TaxpayerProfile)field.Write(profile, value);
        }

        var items = AnswerModel.Items(profile, scope.Kind);
        if (items.Count < scope.Number)
        {
            profile = Resize(profile, scope.Kind, scope.Number);
            items = AnswerModel.Items(profile, scope.Kind);
        }

        var changed = items.ToArray();
        changed[scope.Number - 1] = field.Write(changed[scope.Number - 1], value);
        return (TaxpayerProfile)AnswerModel.ListOf(scope.Kind)!.Write(profile, FieldValue.Items(changed));
    }

    /// <summary>Kürzt oder verlängert die Liste einer Art; vorhandene Einträge behalten ihre Antworten, neue sind leer.</summary>
    public static TaxpayerProfile Resize(TaxpayerProfile profile, ScopeKind kind, int count)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        var list = AnswerModel.ListOf(kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "Der Haushalt ist keine Liste.");
        var items = AnswerModel.Items(profile, kind);
        if (items.Count == count)
        {
            return profile;
        }

        List<object> resized = [.. items.Take(count), .. Enumerable.Range(0, Math.Max(0, count - items.Count)).Select(_ => AnswerModel.Create(kind))];
        return (TaxpayerProfile)list.Write(profile, FieldValue.Items(resized));
    }

    private static void CheckOwner(Scope scope, FieldDefinition field)
    {
        if (field.Owner != scope.Kind)
        {
            throw new ArgumentException($"Das Feld {field.Path} gehört nicht zu {scope}.", nameof(field));
        }
    }
}
