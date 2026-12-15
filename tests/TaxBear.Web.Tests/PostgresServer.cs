using System.Text.RegularExpressions;

using Npgsql;

using TaxBear.Tests.Shared;

using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaxBear.Web.Tests.PostgresServer))]

namespace TaxBear.Web.Tests;

/// <summary>
/// Ein PostgreSQL-Container für alle Tests dieses Projekts, mit demselben Image wie <c>db</c> in <c>docker-compose.yml</c>.
/// Jede App-Instanz bekommt eine eigene Datenbank; die App legt sie beim Start mit der Migration an.
/// </summary>
public sealed partial class PostgresServer : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder(ImageFromCompose()).Build();

    /// <summary>Eine neue, leere Datenbank, wie sie das Postgres-Image im Stack mit <c>POSTGRES_DB</c> anlegt.</summary>
    public string NewDatabase()
    {
        var database = $"taxbear_test_{Guid.NewGuid():N}";
        using var connection = new NpgsqlConnection(container.GetConnectionString());
        connection.Open();
        using var command = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", connection);
        command.ExecuteNonQuery();
        return database;
    }

    /// <summary>
    /// Verbindung zu einer Datenbank im Container. Npgsql behält die Verbindungen einer App im Pool, auch nachdem sie
    /// beendet ist; ruhende Verbindungen schliesst es hier nach 2 statt 300 Sekunden. Sonst sammeln sich bei vielen
    /// App-Instanzen mehr Verbindungen an, als Postgres zulässt («too many clients»).
    /// </summary>
    public string ConnectionStringFor(string database) =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = database,
            ConnectionIdleLifetime = 2,
            ConnectionPruningInterval = 1,
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await container.StartAsync();

    public ValueTask DisposeAsync() => container.DisposeAsync();

    /// <summary>Das Image des Service <c>db</c>, damit Tests und Stack dieselbe Postgres-Version nutzen.</summary>
    internal static string ImageFromCompose()
    {
        var compose = File.ReadAllText(RepositoryLayout.PathOf("docker-compose.yml"));
        var match = PostgresImage().Match(compose);

        return match.Success
            ? match.Groups["image"].Value
            : throw new InvalidOperationException("docker-compose.yml enthält kein Postgres-Image.");
    }

    [GeneratedRegex(@"^\s+image:\s*(?<image>postgres:\S+)\s*$", RegexOptions.Multiline)]
    private static partial Regex PostgresImage();
}
