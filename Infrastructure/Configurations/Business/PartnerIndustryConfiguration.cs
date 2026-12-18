using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class PartnerIndustryConfiguration : IEntityTypeConfiguration<PartnerIndustry>
{
    public void Configure(EntityTypeBuilder<PartnerIndustry> builder)
    {
        builder.ToTable("partner_industries");
        builder.HasKey(e => new { e.PartnerId, e.IndustryId });
        builder.HasIndex(e => e.IndustryId);

        builder.HasOne(e => e.Partner)
            .WithMany(e => e.PartnerIndustries)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Industry)
            .WithMany(e => e.PartnerIndustries)
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
