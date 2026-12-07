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

            builder.Property(p => p.MetaTitle).HasMaxLength(200);

            builder.Property(p => p.MetaDescription).HasMaxLength(320);

            builder.Property(p => p.CanonicalUrl).HasMaxLength(500);

            builder.Property(p => p.NoIndex).IsRequired().HasDefaultValue(false);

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
}
