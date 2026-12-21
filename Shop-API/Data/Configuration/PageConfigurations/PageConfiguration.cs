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

            builder.Property(p => p.Status).HasConversion<int>();

            builder.Property(p => p.IsSystem).IsRequired().HasDefaultValue(false);

            builder.Property(p => p.SeoTitle).HasMaxLength(200);

            builder.Property(p => p.SeoDescription).HasMaxLength(320);

            builder.Property(p => p.ContentJson).IsRequired();

            builder.Property(p => p.RowVersion).IsRowVersion();

            builder.HasIndex(p => p.Slug).IsUnique();

            builder.HasIndex(p => new { p.Status, p.MenuOrder });
        }
    }
}
