using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.DiscountConfigurations
{
    public class DiscountCategoryConfiguration : IEntityTypeConfiguration<DiscountCategory>
    {
        public void Configure(EntityTypeBuilder<DiscountCategory> builder)
        {
            builder.ToTable("DiscountCategories");

            builder.HasKey(c => new { c.DiscountId, c.CategoryId });

            builder.HasOne(c => c.Discount)
                .WithMany(d => d.Categories)
                .HasForeignKey(c => c.DiscountId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Category>()
                .WithMany()
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
