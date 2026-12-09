using TaxBear.Tests.Shared;

namespace TaxBear.Catalog.Tests;

/// <summary>Catalog läuft nur auf dem Server und in der CLI und baut auf Domain auf.</summary>
public class ArchitectureTests
{
    [Fact]
    public void Catalog_references_only_domain()
    {
        string[] expected = ["TaxBear.Domain"];

        Assert.Equal(expected, RepositoryLayout.ProjectReferences("src/TaxBear.Catalog/TaxBear.Catalog.csproj"));
    }
}
