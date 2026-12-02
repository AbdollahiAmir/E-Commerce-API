using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
    {
        public void Configure(EntityTypeBuilder<BlogPost> builder)
        {
            builder.ToTable("BlogPosts");

            builder.Property(p => p.Title).IsRequired().HasMaxLength(200);

            builder.Property(p => p.Slug).IsRequired().HasMaxLength(200);

            builder.Property(p => p.Summary).HasMaxLength(500);

            builder.Property(p => p.Content).IsRequired();

            builder.Property(p => p.PlainText).IsRequired();

            builder.Property(p => p.CoverAlt).HasMaxLength(200);

            builder.HasIndex(p => p.DeletedAt);

            builder.Property(p => p.RowVersion).IsRowVersion();

            builder.HasIndex(p => p.Slug).IsUnique();

            builder.HasIndex(p => new { p.Status, p.PublishedAt });

            builder.HasIndex(p => p.AuthorUserId);

            builder.HasOne(p => p.CoverMedia)
                .WithMany(m => m.BlogCovers)
                .HasForeignKey(p => p.CoverMediaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(p => p.AuthorUserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }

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
