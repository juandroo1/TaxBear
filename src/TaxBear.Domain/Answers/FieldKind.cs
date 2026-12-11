namespace TaxBear.Domain.Answers;

/// <summary>Art eines Feldes; der Name ist der Fragetyp in questions.yaml.</summary>
public enum FieldKind
{
    YesNo,
    Choice,
    MultiChoice,
    Number,
    Amount,
    Year,
    List,
}

/// <summary>Namen der Arten, gleich wie die Fragetypen.</summary>
public static class FieldKinds
{
    public static NameTable<FieldKind> Names { get; } = new(
        (FieldKind.YesNo, "yes_no"),
        (FieldKind.Choice, "choice"),
        (FieldKind.MultiChoice, "multi_choice"),
        (FieldKind.Number, "number"),
        (FieldKind.Amount, "amount"),
        (FieldKind.Year, "year"),
        (FieldKind.List, "list"));
}
