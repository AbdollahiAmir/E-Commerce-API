using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogPostImageConfiguration : IEntityTypeConfiguration<BlogPostImage>
    {
        public void Configure(EntityTypeBuilder<BlogPostImage> builder)
        {
            builder.ToTable("BlogPostImages");

            builder.HasKey(i => new { i.BlogPostId, i.MediaId });

            builder.HasOne(i => i.BlogPost)
                .WithMany(p => p.Images)
                .HasForeignKey(i => i.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.Media)
                .WithMany(m => m.BlogPostImages)
                .HasForeignKey(i => i.MediaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
