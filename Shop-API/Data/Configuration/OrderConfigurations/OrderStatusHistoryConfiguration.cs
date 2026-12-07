using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.OrderModels.CartModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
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
}
