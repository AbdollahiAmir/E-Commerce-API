using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.ProductModels;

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

            builder.Property(p => p.MetaTitle).HasMaxLength(200);

            builder.Property(p => p.MetaDescription).HasMaxLength(320);

            builder.HasIndex(p => p.CategoryId);

            builder.HasOne(p => p.Category)
                .WithMany(c => c.Posts)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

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

    public class BlogCategoryConfiguration : IEntityTypeConfiguration<BlogCategory>
    {
        public void Configure(EntityTypeBuilder<BlogCategory> builder)
        {
            builder.ToTable("BlogCategories");

            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Slug).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Description).HasMaxLength(500);

            builder.Property(c => c.RowVersion).IsRowVersion();

            builder.HasIndex(c => c.Slug).IsUnique();
        }
    }

    public class BlogTagConfiguration : IEntityTypeConfiguration<BlogTag>
    {
        public void Configure(EntityTypeBuilder<BlogTag> builder)
        {
            builder.ToTable("BlogTags");

            builder.Property(t => t.Name).IsRequired().HasMaxLength(40);

            builder.Property(t => t.Slug).IsRequired().HasMaxLength(60);

            builder.HasIndex(t => t.Slug).IsUnique();
        }
    }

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

    public class BlogPostProductConfiguration : IEntityTypeConfiguration<BlogPostProduct>
    {
        public void Configure(EntityTypeBuilder<BlogPostProduct> builder)
        {
            builder.ToTable("BlogPostProducts");

            builder.HasKey(p => new { p.BlogPostId, p.ProductId });

            builder.HasOne(p => p.BlogPost)
                .WithMany(b => b.ProductLinks)
                .HasForeignKey(p => p.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(p => p.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class BlogCommentConfiguration : IEntityTypeConfiguration<BlogComment>
    {
        public void Configure(EntityTypeBuilder<BlogComment> builder)
        {
            builder.ToTable("BlogComments");

            builder.Property(c => c.Body).IsRequired().HasMaxLength(2000);

            builder.HasIndex(c => new { c.BlogPostId, c.Status, c.CreatedAt });

            builder.HasIndex(c => c.ParentId);

            builder.HasIndex(c => new { c.UserId, c.Status });

            builder.HasOne(c => c.BlogPost)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<BlogComment>()
                .WithMany()
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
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
