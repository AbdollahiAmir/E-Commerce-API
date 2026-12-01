using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.Data.Configuration.OrderConfigurations
{
    public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
    {
        public void Configure(EntityTypeBuilder<ReturnRequest> builder)
        {
            builder.ToTable("ReturnRequests");

            builder.Property(r => r.Reason).IsRequired().HasMaxLength(500);

            builder.Property(r => r.AdminNote).HasMaxLength(500);

            builder.Property(r => r.RefundAmount).HasPrecision(18, 2);

            builder.Property(r => r.RefundReference).HasMaxLength(100);

            builder.Property(r => r.RowVersion).IsRowVersion();

            builder.HasIndex(r => r.OrderId);

            builder.HasIndex(r => r.Status);

            builder.HasOne(r => r.Order)
                .WithMany(o => o.Returns)
                .HasForeignKey(r => r.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.ReceivedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.RefundedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ReturnItemConfiguration : IEntityTypeConfiguration<ReturnItem>
    {
        public void Configure(EntityTypeBuilder<ReturnItem> builder)
        {
            builder.ToTable("ReturnItems", table => table.HasCheckConstraint("CK_ReturnItems_Quantity", "[Quantity] > 0"));

            builder.HasIndex(i => new { i.ReturnRequestId, i.OrderItemId }).IsUnique();

            builder.HasOne(i => i.ReturnRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.ReturnRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.OrderItem)
                .WithMany()
                .HasForeignKey(i => i.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}