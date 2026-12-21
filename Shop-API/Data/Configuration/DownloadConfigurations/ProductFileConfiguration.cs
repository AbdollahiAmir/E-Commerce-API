using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.DownloadConfigurations
{
    public class ProductFileConfiguration : IEntityTypeConfiguration<ProductFile>
    {
        public void Configure(EntityTypeBuilder<ProductFile> builder)
        {
            builder.ToTable("ProductFiles", table => table.HasCheckConstraint(
                "CK_ProductFiles_Source",
                "([FileAssetId] IS NOT NULL AND [ExternalUrl] IS NULL) OR ([FileAssetId] IS NULL AND [ExternalUrl] IS NOT NULL)"));

            builder.Property(f => f.Title).IsRequired().HasMaxLength(200);

            builder.Property(f => f.ExternalUrl).HasMaxLength(2000);

            builder.HasOne(f => f.Product)
                .WithMany(p => p.Files)
                .HasForeignKey(f => f.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(f => f.FileAsset)
                .WithMany(a => a.ProductFiles)
                .HasForeignKey(f => f.FileAssetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(f => new { f.ProductId, f.FileAssetId })
                .IsUnique()
                .HasFilter("[FileAssetId] IS NOT NULL");
        }
    }
}
