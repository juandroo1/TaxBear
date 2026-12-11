using TaxBear.Domain.Parameters;
using TaxBear.Domain.Tests.Cases;

namespace TaxBear.Domain.Tests.Parameters;

/// <summary>Parameter und Angebot der Abzüge eines Steuerjahrs aus dem Vertrag der Katalog-API, am Testkatalog 2099.</summary>
public sealed class TaxYearParametersTests : IDisposable
{
    private readonly CaseWorkspace workspace = CaseWorkspace.Create();

    public void Dispose() => workspace.Dispose();

    [Fact]
    public void Jurisdictions_and_tax_kinds_come_from_the_catalog()
    {
        var parameters = workspace.Parameters();

        Assert.Equal(2099, parameters.TaxYear);
        Assert.Equal([JurisdictionId.Be, JurisdictionId.Ch], parameters.Jurisdictions);
        Assert.Equal([TaxKind.Income, TaxKind.Wealth], parameters.TaxKindsOf(JurisdictionId.Be));
        Assert.Equal([TaxKind.Income], parameters.TaxKindsOf(JurisdictionId.Ch));
        Assert.Empty(parameters.TaxKindsOf(new JurisdictionId("zh")));
    }

    [Fact]
    public void Parameters_keep_kind_unit_scope_and_value()
    {
        var parameters = workspace.Parameters();

        Assert.Equal(
            new TaxParameter(ParameterRef.Parse("be:testabzug.max"), ParameterKind.Cap, Unit.Chf, ScopeKind.Person, 1000m, null, false),
            parameters.Find(ParameterRef.Parse("be:testabzug.max")));
        Assert.Equal(0.7m, parameters.Number(ParameterRef.Parse("ch:testabzug.max")));
        Assert.Equal(new MonthDay(3, 31), parameters.Find(ParameterRef.Parse("be:testabzug.stichtag"))!.Date);
        Assert.Null(parameters.Number(ParameterRef.Parse("be:testabzug.stichtag")));
    }

    /// <summary>Ein Parameter ohne Wert ist erfasst, aber leer; ein unbekannter Schlüssel fehlt ganz.</summary>
    [Fact]
    public void Missing_values_stay_empty()
    {
        var parameters = workspace.Parameters();
        var empty = parameters.Find(ParameterRef.Parse("be:testabzug.alter"))!;

        Assert.False(empty.HasValue);
        Assert.Null(parameters.Number(empty.Reference));
        Assert.Null(parameters.Find(ParameterRef.Parse("be:testabzug.fehlt")));
        Assert.Null(parameters.Find(ParameterRef.Parse("zh:testabzug.max")));
    }

    [Fact]
    public void Offer_names_jurisdictions_tax_kinds_and_parameters()
    {
        var offer = workspace.Parameters().Offer("testabzug")!;

        Assert.True(offer.IsOffered(JurisdictionId.Be, TaxKind.Wealth));
        Assert.True(offer.IsOffered(JurisdictionId.Ch, TaxKind.Income));
        Assert.False(offer.IsOffered(JurisdictionId.Ch, TaxKind.Wealth));
        Assert.False(offer.Jurisdictions[JurisdictionId.Be].Automatic);
        Assert.True(offer.Jurisdictions[JurisdictionId.Ch].Automatic);
        Assert.Contains(ParameterRef.Parse("be:testabzug.max"), offer.Jurisdictions[JurisdictionId.Be].Parameters);
        Assert.Equal([ParameterRef.Parse("ch:testabzug.max")], offer.Jurisdictions[JurisdictionId.Ch].Parameters);
        Assert.Null(workspace.Parameters().Offer("fehlt"));
    }

    /// <summary>
    /// Öffentlich fehlen unverifizierte Parameter und Abzüge (AK-6.2); die Regeln sehen nur, was die API liefert. Im
    /// Testkatalog ist nichts verifiziert.
    /// </summary>
    [Fact]
    public void Public_catalog_has_no_unverified_values()
    {
        var parameters = TaxYearParameters.From(TaxBear.Catalog.CatalogExport.Export(workspace.CatalogYear(), includeUnverified: false));

        Assert.Empty(parameters.Parameters);
        Assert.Null(parameters.Offer("testabzug"));
        Assert.Equal([JurisdictionId.Be, JurisdictionId.Ch], parameters.Jurisdictions);
    }
}
