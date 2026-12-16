using TaxBear.Domain.Rules.Berufskosten;
using TaxBear.Domain.Rules.Familie;
using TaxBear.Domain.Rules.Gesundheit;
using TaxBear.Domain.Rules.Selbstaendige;
using TaxBear.Domain.Rules.Uebriges;
using TaxBear.Domain.Rules.Versicherungen;
using TaxBear.Domain.Rules.Vorsorge;
using TaxBear.Domain.Rules.Zuwendungen;

namespace TaxBear.Domain.Rules;

/// <summary>Alle Regeln. Die Fallbeispiele prüfen jede Regel, die hier steht.</summary>
public static class RuleRegistry
{
    public static IReadOnlyList<IDeductionRule> All { get; } =
    [
        new FahrkostenRule(),
        new AuswaertigeVerpflegungRule(),
        new WochenaufenthaltRule(),
        new UebrigeBerufskostenRule(),
        new BerufskostenNebenerwerbRule(),
        new WeiterbildungRule(),
        new Saeule3aRule(),
        new Saeule3aEinkaufRule(),
        new PkEinkaufRule(),
        new BvBeitraegeRule(),
        new AhvNichterwerbstaetigeRule(),
        new VerheiratetenabzugRule(),
        new ZweiverdienerabzugRule(),
        new KinderabzugRule(),
        new AlleinstehendeRule(),
        new KinderdrittbetreuungRule(),
        new AuswaertigeAusbildungRule(),
        new UnterhaltEhegatteRule(),
        new KinderalimenteRule(),
        new VersicherungsabzugRule(),
        new KrankheitskostenRule(),
        new BehinderungskostenRule(),
        new VergabungenRule(),
        new ParteibeitraegeRule(),
        new UnterstuetzungsabzugRule(),
        new SchuldzinsenRule(),
        new AllgemeinerAbzugRule(),
        new KleineEinkommenRule(),
        new SozialversicherungSelbstaendigeRule(),
        new ChecklisteGeschaeftsaufwandRule(),
        new GrundstueckskostenRule(),
    ];
}
