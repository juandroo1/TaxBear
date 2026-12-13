using TaxBear.Catalog;
using TaxBear.Domain.Catalog;
using TaxBear.Domain.Parameters;
using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests.Cases;

/// <summary>Testkatalog 2099 (<see cref="CatalogFixture"/>) und ein Ordner mit Fallbeispielen dazu, beide temporär.</summary>
internal sealed class CaseWorkspace : IDisposable
{
    /// <summary>Angestellte Person: Beim Kanton erfüllt, beim Bund automatisch, mit den Höchstbeträgen des Testkatalogs.</summary>
    public const string Employed =
        """
        # yaml-language-server: $schema=../case.schema.json
        title: "Angestellt"
        description: "Erfundener Fall für die Tests."
        profile:
          marital_status: single
          persons:
            - employment: [employed_main]
        expected:
          testabzug:
            reason: "Unselbständiger Haupterwerb."
            sources:
              - { source: be-test-merkblatt, locator: "Ziffer 10" }
              - { source: ch-test-kreisschreiben, locator: "Ziffer 30" }
            lines:
              - { jurisdiction: be, tax_kind: income, scope: "person:1", status: likely, limit: 1000 }
              - { jurisdiction: be, tax_kind: wealth, scope: "person:1", status: likely, limit: 1000 }
              - { jurisdiction: ch, tax_kind: income, scope: "person:1", status: automatic, limit: 0.7 }
        """;

    /// <summary>Nicht erwerbstätige Person: Der Testabzug ist nicht anwendbar.</summary>
    public const string NotEmployed =
        """
        title: "Nicht erwerbstätig"
        profile:
          persons:
            - employment: [not_employed]
        expected:
          testabzug:
            reason: "Kein unselbständiger Haupterwerb."
            sources:
              - { source: be-test-merkblatt, locator: "Ziffer 10" }
            lines: []
        """;

    /// <summary>Ausnahmen der Abdeckung: Der Testabzug ist bei keiner Steuerhoheit «nicht erfüllt».</summary>
    public const string Exceptions =
        """
        exceptions:
          - rule: testabzug
            jurisdiction: be
            side: not_fulfilled
            reason: "Erfundene Ausnahme für die Tests."
            sources:
              - { source: be-test-merkblatt, locator: "Ziffer 10" }
          - rule: testabzug
            jurisdiction: ch
            side: not_fulfilled
            reason: "Erfundene Ausnahme für die Tests."
            sources:
              - { source: ch-test-kreisschreiben, locator: "Ziffer 30" }
        """;

    private CaseWorkspace(CatalogFixture catalog, string directory)
    {
        Catalog = catalog;
        Root = directory;
    }

    public CatalogFixture Catalog { get; }

    /// <summary>Ordner mit dem Schema; die Fälle liegen in <see cref="CasesDirectory"/>.</summary>
    public string Root { get; }

    public string CasesDirectory => Path.Combine(Root, "2099");

    public static CaseWorkspace Create(bool withPending = true)
    {
        var directory = Path.Combine(Path.GetTempPath(), "taxbear-cases-" + Guid.NewGuid().ToString("N"));
        var workspace = new CaseWorkspace(CatalogFixture.Create(), directory);
        Directory.CreateDirectory(workspace.CasesDirectory);
        if (withPending)
        {
            workspace.Write(CaseLoader.PendingFile, "rules: []");
        }

        return workspace;
    }

    public void Write(string file, string content) =>
        File.WriteAllText(Path.Combine(CasesDirectory, file), content.ReplaceLineEndings("\n") + "\n");

    public CatalogYearResult CatalogYear()
    {
        var result = CatalogValidator.Validate(Catalog.Directory, CatalogFixture.Today);
        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Issues));
        return result.Years.Single();
    }

    public TaxYearCatalog Export() => CatalogExport.Export(CatalogYear(), includeUnverified: true);

    public TaxYearParameters Parameters() => TaxYearParameters.From(Export());

    public CaseSet Load() => CaseLoader.Load(CasesDirectory, CatalogFixture.Year, CatalogYear());

    /// <summary>Lädt die Fälle; sie müssen fehlerfrei sein.</summary>
    public CaseSet LoadValid()
    {
        var set = Load();
        Assert.True(set.Issues.Count == 0, string.Join(Environment.NewLine, set.Issues));
        return set;
    }

    public void Dispose()
    {
        Catalog.Dispose();
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
