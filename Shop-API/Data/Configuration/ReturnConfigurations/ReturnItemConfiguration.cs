using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ReturnModels;

namespace Shop_API.Data.Configuration.ReturnConfigurations
{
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
