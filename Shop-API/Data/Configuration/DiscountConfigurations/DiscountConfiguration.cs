using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.ProductModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.DiscountConfigurations
{
    public class DiscountConfiguration : IEntityTypeConfiguration<Discount>
    {
        public void Configure(EntityTypeBuilder<Discount> builder)
        {
            builder.ToTable("Discounts", table => table.HasCheckConstraint("CK_Discounts_Value", "[Value] > 0"));

            builder.Property(d => d.Code).IsRequired().HasMaxLength(32);

            builder.Property(d => d.Description).HasMaxLength(200);

            builder.Property(d => d.Value).HasPrecision(18, 2);

            builder.Property(d => d.MaxDiscountAmount).HasPrecision(18, 2);

            builder.Property(d => d.MinItemsTotal).HasPrecision(18, 2);

            builder.Property(d => d.RowVersion).IsRowVersion();

            builder.HasIndex(d => d.Code).IsUnique();

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
