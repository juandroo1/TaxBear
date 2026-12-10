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
    public void Data_references_no_other_project()
    {
        Assert.Empty(RepositoryLayout.ProjectReferences("src/TaxBear.Data/TaxBear.Data.csproj"));
    }

    [Fact]
    public void No_component_renders_interactively_on_the_server()
    {
        // Interactive Server und Auto bräuchten eine SignalR-Verbindung; die Antworten müssen im Browser bleiben.
        string[] forbidden = ["InteractiveServer", "InteractiveAuto"];
        string[] generated = ["bin", "obj"];

        var offending = Directory.EnumerateFiles(RepositoryLayout.PathOf("src"), "*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".razor" or ".cs")
            .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Intersect(generated).Any())
            .Where(path => forbidden.Any(word => File.ReadAllText(path).Contains(word, StringComparison.Ordinal)))
            .ToArray();

        Assert.Empty(offending);
    }

    [Fact]
    public void Web_project_always_restores_the_blazor_framework_scripts()
    {
        // Der Docker-Build restored nur mit den Projektdateien; ohne die Einstellung fehlt blazor.web.js im Image.
        var project = RepositoryLayout.LoadProject("src/TaxBear.Web/TaxBear.Web.csproj");

        Assert.Equal("true", project.Descendants("RequiresAspNetWebAssets").Single().Value);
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
