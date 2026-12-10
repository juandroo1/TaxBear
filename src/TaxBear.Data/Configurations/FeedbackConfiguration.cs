using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaxBear.Data.Configurations;

internal sealed class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> builder)
    {
        builder.ToTable("feedback", table =>
        {
            table.HasCheckConstraint("ck_feedback_kind", LowercaseEnum.CheckSql<FeedbackKind>("kind"));
            table.HasCheckConstraint("ck_feedback_status", LowercaseEnum.CheckSql<FeedbackStatus>("status"));
        });

        builder.HasKey(feedback => feedback.Id).HasName("pk_feedback");

        builder.Property(feedback => feedback.Id).HasColumnName("id");
        builder.Property(feedback => feedback.CreatedAt).HasColumnName("created_at");
        builder.Property(feedback => feedback.Year).HasColumnName("year");
        builder.Property(feedback => feedback.RuleId).HasColumnName("rule_id").HasMaxLength(Feedback.RuleIdMaxLength);
        builder.Property(feedback => feedback.Kind).HasColumnName("kind").HasConversion(LowercaseEnum.Converter<FeedbackKind>());
        builder.Property(feedback => feedback.Message).HasColumnName("message").HasMaxLength(Feedback.MessageMaxLength);
        builder.Property(feedback => feedback.Status)
            .HasColumnName("status")
            .HasConversion(LowercaseEnum.Converter<FeedbackStatus>())
            .HasDefaultValue(FeedbackStatus.New);
    }
}
