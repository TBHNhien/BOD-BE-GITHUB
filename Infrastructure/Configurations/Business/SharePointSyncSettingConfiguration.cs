using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SharePointSyncSettingConfiguration : IEntityTypeConfiguration<SharePointSyncSetting>
{
    public void Configure(EntityTypeBuilder<SharePointSyncSetting> builder)
    {
        builder.ToTable("sharepoint_sync_settings", table =>
        {
            table.HasCheckConstraint("ck_sharepoint_sync_settings_url", "share_point_url = '' OR share_point_url ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_sharepoint_sync_settings_site", "(site_hostname = '' AND site_path = '') OR (site_hostname ~ '[^[:space:]]' AND site_path ~ '[^[:space:]]')");
            table.HasCheckConstraint("ck_sharepoint_sync_settings_drive", "drive_name ~ '[^[:space:]]'");
        });

        builder.Property(x => x.SharePointUrl).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.SiteHostname).HasMaxLength(255).IsRequired();
        builder.Property(x => x.SitePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.DriveName).HasMaxLength(200).HasDefaultValue("Documents").IsRequired();
        builder.Property(x => x.RootFolderPath).HasMaxLength(1000);
        builder.Property(x => x.IsEnabled).HasDefaultValue(true).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();

        // Enforce a single active override configuration record at database level.
        builder.HasIndex(x => x.IsActive)
            .IsUnique()
            .HasFilter("is_active = true");
    }
}
