using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.OrderModels.CartModels;
using static Shop_API.Constants.Permissions;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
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
