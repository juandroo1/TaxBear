using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaxBear.Data;

/// <summary>
/// Nur für <c>dotnet ef migrations add</c>. Das Anlegen einer Migration verbindet sich nicht mit der DB,
/// die Verbindung hier enthält deshalb kein Passwort. Die Migrationen führt <c>web</c> beim Start aus.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaxBearDbContext>
{
    public TaxBearDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TaxBearDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=taxbear_design")
            .Options);
}
