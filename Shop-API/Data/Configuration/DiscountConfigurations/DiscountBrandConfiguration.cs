using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.BrandModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.DiscountConfigurations
{
    public class DiscountBrandConfiguration : IEntityTypeConfiguration<DiscountBrand>
    {
        public void Configure(EntityTypeBuilder<DiscountBrand> builder)
        {
            builder.ToTable("DiscountBrands");

            builder.HasKey(b => new { b.DiscountId, b.BrandId });

            builder.HasOne(b => b.Discount)
                .WithMany(d => d.Brands)
                .HasForeignKey(b => b.DiscountId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Brand>()
                .WithMany()
                .HasForeignKey(b => b.BrandId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
