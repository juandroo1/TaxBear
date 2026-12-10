using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaxBear.Data.Configurations;

internal sealed class DailyStatConfiguration : IEntityTypeConfiguration<DailyStat>
{
    public void Configure(EntityTypeBuilder<DailyStat> builder)
    {
        builder.ToTable("daily_stats", table =>
        {
            table.HasCheckConstraint("ck_daily_stats_started", "started >= 0");
            table.HasCheckConstraint("ck_daily_stats_completed", "completed >= 0");
        });

        builder.HasKey(stat => new { stat.Day, stat.Year }).HasName("pk_daily_stats");

        builder.Property(stat => stat.Day).HasColumnName("day");
        builder.Property(stat => stat.Year).HasColumnName("year");
        builder.Property(stat => stat.Started).HasColumnName("started").HasDefaultValue(0);
        builder.Property(stat => stat.Completed).HasColumnName("completed").HasDefaultValue(0);
    }
}
