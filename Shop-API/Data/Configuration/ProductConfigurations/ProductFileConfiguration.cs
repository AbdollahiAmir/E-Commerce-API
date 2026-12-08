using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.ProductConfigurations
{
    public class ProductFileConfiguration : IEntityTypeConfiguration<ProductFile>
    {
        public void Configure(EntityTypeBuilder<ProductFile> builder)
        {
            builder.ToTable("ProductFiles", table => table.HasCheckConstraint(
                "CK_ProductFiles_Source",
                "([StorageKey] IS NOT NULL AND [ExternalUrl] IS NULL) OR ([StorageKey] IS NULL AND [ExternalUrl] IS NOT NULL)"));

            builder.Property(f => f.Title).IsRequired().HasMaxLength(200);

            builder.Property(f => f.StorageKey).HasMaxLength(500);

            builder.Property(f => f.ExternalUrl).HasMaxLength(2000);

            builder.Property(f => f.FileName).HasMaxLength(255);

            builder.HasOne(f => f.Product)
                .WithMany(p => p.Files)
                .HasForeignKey(f => f.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
