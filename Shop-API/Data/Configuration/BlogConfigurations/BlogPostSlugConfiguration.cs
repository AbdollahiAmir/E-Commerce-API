using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogPostSlugConfiguration : IEntityTypeConfiguration<BlogPostSlug>
    {
        public void Configure(EntityTypeBuilder<BlogPostSlug> builder)
        {
            builder.ToTable("BlogPostSlugs");

            builder.Property(s => s.Slug).IsRequired().HasMaxLength(200);

            builder.HasIndex(s => s.Slug).IsUnique();

            builder.HasOne(s => s.BlogPost)
                .WithMany(p => p.OldSlugs)
                .HasForeignKey(s => s.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
