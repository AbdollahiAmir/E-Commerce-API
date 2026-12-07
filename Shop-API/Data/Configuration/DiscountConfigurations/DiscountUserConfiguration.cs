using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.ProductModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.DiscountConfigurations
{
    public class DiscountUserConfiguration : IEntityTypeConfiguration<DiscountUser>
    {
        public void Configure(EntityTypeBuilder<DiscountUser> builder)
        {
            builder.ToTable("DiscountUsers");

            builder.HasKey(u => new { u.DiscountId, u.UserId });

            builder.HasOne(u => u.Discount)
                .WithMany(d => d.Users)
                .HasForeignKey(u => u.DiscountId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
