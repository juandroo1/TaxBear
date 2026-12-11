namespace TaxBear.Domain.Parameters;

/// <summary>
/// Bei welchen Steuerhoheiten und Steuerarten es einen Abzug im Steuerjahr gibt, nach <c>deductions.yaml</c>. Daraus folgt,
/// wann eine Regel «gibt es nicht» meldet (Entscheidungsprotokoll vom 2026-12-11).
/// </summary>
public sealed record DeductionOffer(string DeductionId, IReadOnlyDictionary<JurisdictionId, OfferedJurisdiction> Jurisdictions)
{
    public bool IsOffered(JurisdictionId jurisdiction) => Jurisdictions.ContainsKey(jurisdiction);

    public bool IsOffered(JurisdictionId jurisdiction, TaxKind taxKind) =>
        Jurisdictions.TryGetValue(jurisdiction, out var offered) && offered.TaxKinds.Contains(taxKind);
}

/// <summary>
/// Ein Abzug bei einer Steuerhoheit: seine Steuerarten, ob die Quelle ihn als automatisch gewährt ausweist, und die
/// Parameter, die er bei dieser Steuerhoheit nutzt.
/// </summary>
public sealed record OfferedJurisdiction(IReadOnlyList<TaxKind> TaxKinds, bool Automatic, IReadOnlyList<ParameterRef> Parameters);
