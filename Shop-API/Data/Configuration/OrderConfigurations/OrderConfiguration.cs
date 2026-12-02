using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.OrderModels.CartModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.ToTable("CartItems", table => table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));

            builder.HasIndex(c => new { c.UserId, c.ProductVariantId }).IsUnique();

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(c => c.ProductVariant)
                .WithMany()
                .HasForeignKey(c => c.ProductVariantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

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

    public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.ToTable("OrderStatusHistories");

            builder.Property(h => h.Note).HasMaxLength(500);

            builder.HasIndex(h => h.OrderId);

            builder.HasOne<Order>()
                .WithMany(o => o.History)
                .HasForeignKey(h => h.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments");

            builder.Property(p => p.Authority).IsRequired().HasMaxLength(64);

            builder.Property(p => p.CardPan).HasMaxLength(32);

            builder.Property(p => p.RefundReference).HasMaxLength(100);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(p => p.RefundedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => p.Authority).IsUnique();

            builder.HasIndex(p => new { p.Status, p.NextCheckAt });

            builder.HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(p => p.RowVersion).IsRowVersion();
        }
    }
}