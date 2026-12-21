using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Configuration.PageConfigurations
{
    public class PageImageConfiguration : IEntityTypeConfiguration<PageImage>
    {
        public void Configure(EntityTypeBuilder<PageImage> builder)
        {
            builder.ToTable("PageImages");

            builder.HasKey(i => new { i.PageId, i.MediaId });

            builder.HasOne(i => i.Page)
                .WithMany(p => p.Images)
                .HasForeignKey(i => i.PageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.Media)
                .WithMany(m => m.PageImages)
                .HasForeignKey(i => i.MediaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
