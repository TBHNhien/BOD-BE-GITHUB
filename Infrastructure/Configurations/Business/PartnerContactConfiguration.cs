using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class PartnerContactConfiguration : IEntityTypeConfiguration<PartnerContact>
{
    public void Configure(EntityTypeBuilder<PartnerContact> builder)
    {
        builder.ToTable("partner_contacts", table =>
        {
            table.HasCheckConstraint("ck_partner_contacts_name", "name ~ '[^[:space:]]'");
        });

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(100);
        builder.Property(e => e.Phone).HasMaxLength(32);
        builder.Property(e => e.Email).HasMaxLength(254);
        builder.Property(e => e.Notes).HasMaxLength(500);

        builder.HasIndex(e => e.PartnerId);

        builder.HasOne(e => e.Partner)
            .WithMany(p => p.Contacts)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
