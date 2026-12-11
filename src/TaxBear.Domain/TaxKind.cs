namespace TaxBear.Domain;

/// <summary>Steuerart: Einkommen oder Vermögen (Vermögen nur beim Kanton).</summary>
public enum TaxKind
{
    Income,
    Wealth,
}

/// <summary>Namen der Steuerarten im Katalog.</summary>
public static class TaxKinds
{
    public static NameTable<TaxKind> Names { get; } = new((TaxKind.Income, "income"), (TaxKind.Wealth, "wealth"));
}
