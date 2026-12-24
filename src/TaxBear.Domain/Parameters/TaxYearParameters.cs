using System.Text.Json;

using TaxBear.Domain.Catalog;

namespace TaxBear.Domain.Parameters;

/// <summary>
/// Was die Regeln aus dem Katalog eines Steuerjahrs brauchen: Steuerhoheiten mit ihren Steuerarten, die Parameter mit
/// Art, Einheit und Bezug und je Abzug, bei welchen Steuerhoheiten und Steuerarten es ihn gibt. Gebaut aus dem Vertrag der
/// Katalog-API; öffentlich enthält er nur verifizierte Parameter und Abzüge (AK-6.2).
/// </summary>
public sealed class TaxYearParameters
{
    private readonly Dictionary<JurisdictionId, IReadOnlyList<TaxKind>> taxKinds;
    private readonly Dictionary<ParameterRef, TaxParameter> parameters;
    private readonly Dictionary<string, DeductionOffer> offers;

    private TaxYearParameters(
        int taxYear,
        List<JurisdictionId> jurisdictions,
        Dictionary<JurisdictionId, IReadOnlyList<TaxKind>> taxKinds,
        Dictionary<ParameterRef, TaxParameter> parameters,
        Dictionary<string, DeductionOffer> offers)
    {
        TaxYear = taxYear;
        Jurisdictions = jurisdictions;
        this.taxKinds = taxKinds;
        this.parameters = parameters;
        this.offers = offers;
    }

    public int TaxYear { get; }

    /// <summary>Steuerhoheiten in der Reihenfolge des Katalogs.</summary>
    public IReadOnlyList<JurisdictionId> Jurisdictions { get; }

    public IReadOnlyCollection<TaxParameter> Parameters => parameters.Values;

    /// <summary>Steuerarten einer Steuerhoheit; leer, wenn es sie im Steuerjahr nicht gibt.</summary>
    public IReadOnlyList<TaxKind> TaxKindsOf(JurisdictionId jurisdiction) =>
        taxKinds.TryGetValue(jurisdiction, out var kinds) ? kinds : [];

    /// <summary>Der Parameter oder <c>null</c>, wenn er im Katalog fehlt (öffentlich: weil er nicht verifiziert ist).</summary>
    public TaxParameter? Find(ParameterRef reference) => parameters.GetValueOrDefault(reference);

    /// <summary>Der Zahlenwert oder <c>null</c>, wenn der Parameter oder sein Wert fehlt.</summary>
    public decimal? Number(ParameterRef reference) => Find(reference)?.Number;

    /// <summary>Wo es den Abzug gibt, oder <c>null</c>, wenn er im Katalog des Steuerjahrs fehlt.</summary>
    public DeductionOffer? Offer(string deductionId) => offers.GetValueOrDefault(deductionId);

    public static TaxYearParameters From(TaxYearCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var jurisdictions = new List<JurisdictionId>();
        var taxKinds = new Dictionary<JurisdictionId, IReadOnlyList<TaxKind>>();
        foreach (var (name, jurisdiction) in catalog.Jurisdictions)
        {
            var id = new JurisdictionId(name);
            jurisdictions.Add(id);
            taxKinds[id] = [.. jurisdiction.TaxKinds.Select(TaxKinds.Names.Parse)];
        }

        var parameters = new Dictionary<ParameterRef, TaxParameter>();
        foreach (var (name, list) in catalog.Parameters)
        {
            var jurisdiction = new JurisdictionId(name);
            foreach (var parameter in list)
            {
                var reference = new ParameterRef(jurisdiction, parameter.Key);
                var unit = Units.Names.Parse(parameter.Unit);
                var (number, date) = Value(reference, unit, parameter.Value);
                parameters[reference] = new TaxParameter(
                    reference,
                    ParameterKinds.Names.Parse(parameter.Kind),
                    unit,
                    ScopeKinds.Names.Parse(parameter.Scope),
                    number,
                    date,
                    parameter.Verified);
            }
        }

        var offers = new Dictionary<string, DeductionOffer>(StringComparer.Ordinal);
        foreach (var deduction in catalog.Deductions)
        {
            var offered = new Dictionary<JurisdictionId, OfferedJurisdiction>();
            foreach (var (name, part) in deduction.Jurisdictions)
            {
                var jurisdiction = new JurisdictionId(name);
                offered[jurisdiction] = new OfferedJurisdiction(
                    [.. part.TaxKinds.Select(TaxKinds.Names.Parse)],
                    part.Automatic,
                    [.. (part.Parameters ?? []).Select(key => new ParameterRef(jurisdiction, key))]);
            }

            offers[deduction.Id] = new DeductionOffer(deduction.Id, offered, [.. deduction.Messages?.Keys ?? []]);
        }

        return new TaxYearParameters(catalog.TaxYear, jurisdictions, taxKinds, parameters, offers);
    }

    private static (decimal? Number, MonthDay? Date) Value(ParameterRef reference, Unit unit, JsonElement? value) =>
        value switch
        {
            null or { ValueKind: JsonValueKind.Null } => (null, null),
            { ValueKind: JsonValueKind.Number } number when unit != Unit.MonthDay => (number.GetDecimal(), null),
            { ValueKind: JsonValueKind.String } text when unit == Unit.MonthDay && MonthDay.TryParse(text.GetString(), out var date) => (null, date),
            _ => throw new FormatException($"Der Wert von {reference} passt nicht zur Einheit {Units.Names.NameOf(unit)}."),
        };
}
