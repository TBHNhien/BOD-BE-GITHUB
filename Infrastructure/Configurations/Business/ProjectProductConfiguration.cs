using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectProductConfiguration : IEntityTypeConfiguration<ProjectProduct>
{
    public void Configure(EntityTypeBuilder<ProjectProduct> builder)
    {
        builder.ToTable("project_products", table =>
            table.HasCheckConstraint("ck_project_products_relation_type", "relation_type ~ '[^[:space:]]'"));

        builder.HasKey(e => new { e.ProjectId, e.ProductId, e.RelationType });
        builder.Property(e => e.RelationType).HasMaxLength(50);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(e => e.Project)
            .WithMany(e => e.ProjectProducts)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Product)
            .WithMany(e => e.ProjectProducts)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
