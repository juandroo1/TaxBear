using System.Xml.Linq;

namespace TaxBear.Tests.Shared;

/// <summary>
/// Findet das Repository und liest Solution- und Projektdateien für die Architekturtests.
/// Wird als Datei in die Testprojekte verlinkt.
/// </summary>
internal static class RepositoryLayout
{
    private const string SolutionFile = "TaxBear.slnx";

    public static string Root { get; } = FindRoot();

    public static string PathOf(string relativePath) => Path.Combine(Root, relativePath);

    public static XDocument LoadProject(string relativePath) => XDocument.Load(PathOf(relativePath));

    /// <summary>Projekte der Solution als Pfade relativ zum Repository, mit «/» getrennt und sortiert.</summary>
    public static string[] SolutionProjects() =>
        [.. XDocument.Load(PathOf(SolutionFile))
            .Descendants("Project")
            .Select(project => Normalize((string)project.Attribute("Path")!))
            .Order(StringComparer.Ordinal)];

    /// <summary>Namen der Projekte, die ein Projekt direkt referenziert, sortiert.</summary>
    public static string[] ProjectReferences(string relativePath) =>
        [.. LoadProject(relativePath)
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(Normalize((string)reference.Attribute("Include")!)))
            .Order(StringComparer.Ordinal)];

    /// <summary>Alle Projektdateien im Repository, ohne Build-Ausgaben.</summary>
    public static string[] AllProjects() =>
        [.. Directory.EnumerateFiles(Root, "*.csproj", SearchOption.AllDirectories)
            .Select(path => Normalize(Path.GetRelativePath(Root, path)))
            .Where(path => !path.Split('/').Any(part => part is "bin" or "obj" or ".git"))
            .Order(StringComparer.Ordinal)];

    private static string Normalize(string path) => path.Replace('\\', '/');

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"{SolutionFile} wurde oberhalb von {AppContext.BaseDirectory} nicht gefunden.");
    }
}
