namespace TaxBear.Domain.Conditions;

/// <summary>Ergebnis einer Bedingung: nicht erfüllt, unklar («weiss nicht») oder erfüllt.</summary>
public enum Truth
{
    False,
    Unknown,
    True,
}

/// <summary>Dreiwertige Logik nach Kleene (Entscheidungsprotokoll vom 2026-12-11).</summary>
public static class TruthLogic
{
    public static Truth Of(bool value) => value ? Truth.True : Truth.False;

    /// <summary>Erfüllt nur, wenn beide erfüllt sind; nicht erfüllt, sobald eine nicht erfüllt ist; sonst unklar.</summary>
    public static Truth And(this Truth left, Truth right) => (Truth)Math.Min((int)left, (int)right);

    /// <summary>Erfüllt, sobald eine erfüllt ist; nicht erfüllt nur, wenn beide nicht erfüllt sind; sonst unklar.</summary>
    public static Truth Or(this Truth left, Truth right) => (Truth)Math.Max((int)left, (int)right);

    /// <summary>Unklar bleibt unklar.</summary>
    public static Truth Not(this Truth value) => (Truth)((int)Truth.True - (int)value);
}
