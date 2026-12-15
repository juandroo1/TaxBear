using TaxBear.Tests.Shared;

using YamlDotNet.RepresentationModel;

namespace TaxBear.Web.Tests;

/// <summary>
/// Backup der DB in Produktion (Task 6.2; Entscheidungsprotokoll vom 2026-12-15). Was der Dienst <c>backup</c> tut,
/// prüft die CI am laufenden Produktions-Stack («Backup und Wiederherstellung prüfen»); hier nur, was die Dateien
/// festlegen.
/// </summary>
public sealed class BackupServiceTests
{
    private const string Production = "docker-compose.prod.yml";

    /// <summary><c>pg_dump</c> darf nicht älter sein als der Server, und <c>pg_restore</c> liest keine Backups einer neueren Version.</summary>
    [Fact]
    public void Backup_uses_the_same_postgres_image_as_the_database()
    {
        var database = ServiceImage(Production, "db") ?? PostgresServer.ImageFromCompose();

        Assert.StartsWith("postgres:", database, StringComparison.Ordinal);
        Assert.Equal(database, ServiceImage(Production, "backup"));
    }

    private static string? ServiceImage(string file, string service)
    {
        var yaml = new YamlStream();
        using (var reader = new StreamReader(RepositoryLayout.PathOf(file)))
        {
            yaml.Load(reader);
        }

        var services = (YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode)["services"];
        var definition = (YamlMappingNode)services[service];

        return definition.Children.TryGetValue("image", out var image) ? ((YamlScalarNode)image).Value : null;
    }
}
