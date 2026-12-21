using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.Data.Configuration.DownloadConfigurations
{
    public class DownloadRecordConfiguration : IEntityTypeConfiguration<DownloadRecord>
    {
        public void Configure(EntityTypeBuilder<DownloadRecord> builder)
        {
            builder.ToTable("DownloadRecords");

            builder.HasIndex(r => new { r.OrderItemId, r.ProductFileId }).IsUnique();

            builder.HasOne(r => r.OrderItem)
                .WithMany()
                .HasForeignKey(r => r.OrderItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(r => r.ProductFile)
                .WithMany()
                .HasForeignKey(r => r.ProductFileId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
