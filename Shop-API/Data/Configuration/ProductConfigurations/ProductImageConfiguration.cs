using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.ProductConfigurations
{
    public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(EntityTypeBuilder<ProductImage> builder)
        {
            builder.ToTable("ProductImages", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductImages_DisplayOrder",
                    "[DisplayOrder] >= 0");
            });

            builder.HasKey(i => i.Id);

            builder.Property(i => i.MediaId)
                .IsRequired();

            builder.Property(i => i.AltText)
                .HasMaxLength(250);

            builder.Property(i => i.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(i => i.IsMain)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(i => i.CreatedAt)
                .IsRequired();

            builder.HasIndex(i => new
            {
                i.ProductId,
                i.IsMain
            })
                .IsUnique()
                .HasFilter("[IsMain] = 1");

            builder.HasIndex(i => new
            {
                i.ProductId,
                i.MediaId
            })
                .IsUnique();

            builder.HasOne(i => i.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(i => i.ProductId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.Media)
                .WithMany(m => m.ProductImages)
                .HasForeignKey(i => i.MediaId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(i => i.RowVersion)
                .IsRowVersion();
        }
    }
}