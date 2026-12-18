using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CrmLeadIndustryConfiguration : IEntityTypeConfiguration<CrmLeadIndustry>
{
    public void Configure(EntityTypeBuilder<CrmLeadIndustry> builder)
    {
        builder.ToTable("crm_lead_industries");
        builder.HasKey(e => new { e.CrmLeadId, e.IndustryId });
        builder.HasIndex(e => e.IndustryId);

        builder.HasOne(e => e.CrmLead)
            .WithMany(e => e.LeadIndustries)
            .HasForeignKey(e => e.CrmLeadId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Industry)
            .WithMany(e => e.CrmLeadIndustries)
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
