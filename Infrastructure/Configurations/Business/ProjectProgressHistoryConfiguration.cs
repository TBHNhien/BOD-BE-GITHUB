using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectProgressHistoryConfiguration : IEntityTypeConfiguration<ProjectProgressHistory>
{
    public void Configure(EntityTypeBuilder<ProjectProgressHistory> builder)
    {
        builder.ToTable("project_progress_histories", table =>
        {
            table.HasCheckConstraint("ck_project_progress_planned_percent", "planned_progress_percent BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_project_progress_histories_progress_percent", "progress_percent BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_project_progress_histories_schedule_status", "schedule_status ~ '[^[:space:]]'");

        });

        builder.Property(e => e.PlannedProgressPercent).HasPrecision(5, 2);
        builder.HasIndex(e => new { e.ProjectId, e.ReportDate, e.RecordedAt, e.Id }).IsDescending(false, true, true, true);
        builder.Property(e => e.ProgressPercent).HasPrecision(5, 2);
        builder.Property(e => e.ScheduleStatus).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Summary).HasMaxLength(4000).IsRequired();
        builder.Property(e => e.Blockers).HasMaxLength(4000);
        builder.Property(e => e.RecordedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.HasIndex(e => new { e.ProjectId, e.RecordedAt }).IsDescending(false, true);

        builder.HasOne(e => e.Project)
            .WithMany(e => e.ProgressHistories)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.UpdatedByUser)
            .WithMany()
            .HasForeignKey(e => e.UpdatedByUserId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
