using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectContractConfiguration : IEntityTypeConfiguration<ProjectContract>
{
    public void Configure(EntityTypeBuilder<ProjectContract> builder)
    {
        builder.ToTable("project_contracts", table =>
        {
            table.HasCheckConstraint("ck_project_contracts_number_name",
                "contract_number ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_project_contracts_status",
                "status IN ('DRAFT', 'SIGNED', 'EFFECTIVE', 'EXPIRED', 'LIQUIDATED', 'TERMINATED')");
            table.HasCheckConstraint("ck_project_contracts_contract_value",
                "contract_value >= 0 AND contract_value <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_contracts_tax_amount",
                "tax_amount >= 0 AND tax_amount <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_contracts_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("ck_project_contracts_effective_expiry", "effective_date <= expiry_date");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("project_id").ValueGeneratedNever();
        builder.Property(e => e.ContractNumber).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.ContractValue).HasPrecision(19, 2);
        builder.Property(e => e.TaxAmount).HasPrecision(19, 2);
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("VND");
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.PaymentTerms).HasMaxLength(2000);
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.MissingSignedCopyReason).HasMaxLength(2000);
        builder.Property(e => e.LastCorrectionReason).HasMaxLength(2000);
        foreach (var name in new[] { "OurSignerName", "OurSignerTitle", "CustomerSignerName", "CustomerSignerTitle" })
            builder.Property<string?>(name).HasMaxLength(200);
        builder.HasOne<Domain.Entities.System.ApplicationUser>().WithMany().HasForeignKey(e => e.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Entities.System.ApplicationUser>().WithMany().HasForeignKey(e => e.ConfirmedByUserId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Project)
            .WithOne(e => e.Contract)
            .HasForeignKey<ProjectContract>(e => e.Id)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
