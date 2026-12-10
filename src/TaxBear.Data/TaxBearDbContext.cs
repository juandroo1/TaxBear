using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TaxBear.Data;

/// <summary>Datenbank von TaxBear: Feedback, Tageszähler und die Schlüssel von Data Protection. Der Katalog liegt nicht hier.</summary>
public sealed class TaxBearDbContext(DbContextOptions<TaxBearDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Feedback> Feedback => Set<Feedback>();

    public DbSet<DailyStat> DailyStats => Set<DailyStat>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxBearDbContext).Assembly);
}
