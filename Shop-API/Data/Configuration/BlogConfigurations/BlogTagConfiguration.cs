using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.BlogModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogTagConfiguration : IEntityTypeConfiguration<BlogTag>
    {
        public void Configure(EntityTypeBuilder<BlogTag> builder)
        {
            builder.ToTable("BlogTags");

            builder.Property(t => t.Name).IsRequired().HasMaxLength(40);

            builder.Property(t => t.Slug).IsRequired().HasMaxLength(60);

            builder.Property(t => t.MetaTitle).HasMaxLength(200);

            builder.Property(t => t.MetaDescription).HasMaxLength(320);

            builder.Property(t => t.CanonicalUrl).HasMaxLength(500);

            builder.Property(t => t.NoIndex).IsRequired().HasDefaultValue(false);

            builder.HasIndex(t => t.Slug).IsUnique();
        }
    }
}
