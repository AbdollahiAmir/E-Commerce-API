using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.OrderModels.CartModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("Orders");

            builder.Property(o => o.ItemsTotal).HasPrecision(18, 2);

            builder.Property(o => o.ShippingCost).HasPrecision(18, 2);

            builder.Property(o => o.Total).HasPrecision(18, 2);

            builder.Property(o => o.DiscountAmount).HasPrecision(18, 2);

            builder.Property(o => o.DiscountCode).HasMaxLength(32);

            builder.HasIndex(o => new { o.DiscountId, o.UserId });

            builder.HasOne<Discount>()
                .WithMany()
                .HasForeignKey(o => o.DiscountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(o => o.ReceiverName).IsRequired().HasMaxLength(100);

            builder.Property(o => o.ReceiverPhone).IsRequired().HasMaxLength(11);

            builder.Property(o => o.ProvinceName).IsRequired().HasMaxLength(100);

            builder.Property(o => o.CityName).IsRequired().HasMaxLength(100);

            builder.Property(o => o.PostalCode).IsRequired().HasMaxLength(10);

            builder.Property(o => o.AddressLine).IsRequired().HasMaxLength(500);

            builder.Property(o => o.TrackingCode).HasMaxLength(100);

            builder.HasIndex(o => o.UserId);

            builder.HasIndex(o => new { o.Status, o.ExpiresAt });

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(o => o.RowVersion).IsRowVersion();
        }
    }
}
