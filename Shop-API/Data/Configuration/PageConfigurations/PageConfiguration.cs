using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Configuration.PageConfigurations
{
    public class PageConfiguration : IEntityTypeConfiguration<Page>
    {
        public void Configure(EntityTypeBuilder<Page> builder)
        {
            builder.ToTable("Pages");
            builder.Property(p => p.Slug).IsRequired().HasMaxLength(100);
            builder.Property(p => p.Title).IsRequired().HasMaxLength(150);
            builder.Property(p => p.Type).IsRequired().HasMaxLength(10);
            builder.Property(p => p.SystemKey).HasMaxLength(80);
            builder.Property(p => p.Content);
            builder.Property(p => p.MetaTitle).HasMaxLength(200);
            builder.Property(p => p.MetaDescription).HasMaxLength(320);
            builder.Property(p => p.MetaKeywords).HasMaxLength(500);
            builder.Property(p => p.Status).HasConversion<int>();
            builder.Property(p => p.IsSystem).IsRequired().HasDefaultValue(false);
            builder.Property(p => p.SeoTitle).HasMaxLength(200);
            builder.Property(p => p.SeoDescription).HasMaxLength(320);
            builder.Property(p => p.ContentJson);
            builder.Property(p => p.RowVersion).IsRowVersion();
            builder.HasIndex(p => p.Slug).IsUnique();
            builder.HasIndex(p => p.SystemKey).IsUnique().HasFilter("[SystemKey] IS NOT NULL");
            builder.HasIndex(p => new { p.Type, p.IsActive });
        }
    }
}