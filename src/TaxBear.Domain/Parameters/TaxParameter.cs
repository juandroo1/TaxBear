namespace TaxBear.Domain.Parameters;

/// <summary>
/// Ein Parameter eines Steuerjahrs mit Art, Einheit und Bezug (plan.md, Abschnitt 3, «Parameter»). Ohne erfassten Wert
/// sind <see cref="Number"/> und <see cref="Date"/> leer; Tag und Monat (Einheit <c>month_day</c>) stehen in
/// <see cref="Date"/>, alle anderen Werte in <see cref="Number"/>, Prozent als Zahl in Prozent (3 = 3 %).
/// </summary>
public sealed record TaxParameter(
    ParameterRef Reference,
    ParameterKind Kind,
    Unit Unit,
    ScopeKind Scope,
    decimal? Number,
    MonthDay? Date,
    bool Verified)
{
    public bool HasValue => Number is not null || Date is not null;
}
