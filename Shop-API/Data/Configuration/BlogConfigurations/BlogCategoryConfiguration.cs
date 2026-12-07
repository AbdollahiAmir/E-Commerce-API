using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.BlogModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogCategoryConfiguration : IEntityTypeConfiguration<BlogCategory>
    {
        public void Configure(EntityTypeBuilder<BlogCategory> builder)
        {
            builder.ToTable("BlogCategories");

            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Slug).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Description).HasMaxLength(500);

            builder.Property(c => c.MetaTitle).HasMaxLength(200);

            builder.Property(c => c.MetaDescription).HasMaxLength(320);

            builder.Property(c => c.CanonicalUrl).HasMaxLength(500);

            builder.Property(c => c.NoIndex).IsRequired().HasDefaultValue(false);

            builder.Property(c => c.RowVersion).IsRowVersion();

            builder.HasIndex(c => c.Slug).IsUnique();
        }
    }
}
