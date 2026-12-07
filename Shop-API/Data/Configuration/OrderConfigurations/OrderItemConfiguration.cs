using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.OrderModels.CartModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("OrderItems", table => table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0"));

            builder.Property(i => i.ProductName).IsRequired().HasMaxLength(200);

            builder.Property(i => i.Sku).IsRequired().HasMaxLength(100);

            builder.Property(i => i.VariantTitle).HasMaxLength(3000);

            builder.Property(i => i.UnitPrice).HasPrecision(18, 2);

            builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);

            builder.HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.ProductVariant)
                .WithMany()
                .HasForeignKey(i => i.ProductVariantId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
