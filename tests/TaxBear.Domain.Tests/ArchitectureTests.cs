using TaxBear.Tests.Shared;

namespace TaxBear.Domain.Tests;

/// <summary>Domain läuft auch im Browser und bleibt frei von Infrastruktur (CLAUDE.md, Projektstruktur).</summary>
public class ArchitectureTests
{
    private const string DomainProject = "src/TaxBear.Domain/TaxBear.Domain.csproj";

    [Fact]
    public void Domain_has_no_dependencies()
    {
        var project = RepositoryLayout.LoadProject(DomainProject);

        Assert.Equal("Microsoft.NET.Sdk", (string?)project.Root?.Attribute("Sdk"));
        Assert.Empty(project.Descendants("ProjectReference"));
        Assert.Empty(project.Descendants("PackageReference"));
        Assert.Empty(project.Descendants("FrameworkReference"));
    }

    [Fact]
    public void Domain_is_marked_as_trimmable()
    {
        var project = RepositoryLayout.LoadProject(DomainProject);

        Assert.Equal("true", project.Descendants("IsTrimmable").Single().Value);
    }
}
