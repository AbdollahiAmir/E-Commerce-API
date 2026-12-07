using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogPostTagConfiguration : IEntityTypeConfiguration<BlogPostTag>
    {
        public void Configure(EntityTypeBuilder<BlogPostTag> builder)
        {
            builder.ToTable("BlogPostTags");

            builder.HasKey(t => new { t.BlogPostId, t.TagId });

            builder.HasIndex(t => t.TagId);

            builder.HasOne(t => t.BlogPost)
                .WithMany(p => p.Tags)
                .HasForeignKey(t => t.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(t => t.Tag)
                .WithMany(t => t.Posts)
                .HasForeignKey(t => t.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
