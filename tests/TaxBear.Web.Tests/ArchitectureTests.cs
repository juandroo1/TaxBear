using System.Xml.Linq;

using TaxBear.Tests.Shared;

namespace TaxBear.Web.Tests;

/// <summary>Projektstruktur gemäss CLAUDE.md und zentrale Build-Einstellungen.</summary>
public class ArchitectureTests
{
    private const string E2EProject = "tests/TaxBear.E2E/TaxBear.E2E.csproj";

    [Fact]
    public void Solution_contains_the_projects_from_claude_md()
    {
        string[] expected =
        [
            "src/TaxBear.Catalog/TaxBear.Catalog.csproj",
            "src/TaxBear.Data/TaxBear.Data.csproj",
            "src/TaxBear.Domain/TaxBear.Domain.csproj",
            "src/TaxBear.Web.Client/TaxBear.Web.Client.csproj",
            "src/TaxBear.Web/TaxBear.Web.csproj",
            "tests/TaxBear.Catalog.Tests/TaxBear.Catalog.Tests.csproj",
            "tests/TaxBear.Domain.Tests/TaxBear.Domain.Tests.csproj",
            "tests/TaxBear.Web.Tests/TaxBear.Web.Tests.csproj",
        ];

        Assert.Equal(expected, RepositoryLayout.SolutionProjects());
    }

    [Fact]
    public void E2E_project_exists_outside_the_solution()
    {
        Assert.True(File.Exists(RepositoryLayout.PathOf(E2EProject)), $"{E2EProject} fehlt.");
        Assert.DoesNotContain(E2EProject, RepositoryLayout.SolutionProjects());
    }

    [Fact]
    public void Web_client_references_only_domain()
    {
        string[] expected = ["TaxBear.Domain"];

        Assert.Equal(expected, RepositoryLayout.ProjectReferences("src/TaxBear.Web.Client/TaxBear.Web.Client.csproj"));
    }

    [Fact]
    public void Central_build_settings_enable_nullable_and_warnings_as_errors()
    {
        var props = XDocument.Load(RepositoryLayout.PathOf("Directory.Build.props"));

        Assert.Equal("enable", props.Descendants("Nullable").Single().Value);
        Assert.Equal("true", props.Descendants("TreatWarningsAsErrors").Single().Value);
    }

    [Fact]
    public void No_project_overrides_the_central_build_settings()
    {
        string[] centralSettings = ["Nullable", "TreatWarningsAsErrors", "WarningsNotAsErrors"];

        var overriding = RepositoryLayout.AllProjects()
            .Where(path => RepositoryLayout.LoadProject(path)
                .Descendants()
                .Any(element => centralSettings.Contains(element.Name.LocalName)))
            .ToArray();

        Assert.Empty(overriding);
    }
}
