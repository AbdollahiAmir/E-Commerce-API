using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Configuration.PageConfigurations
{
    public class PageConfiguration : IEntityTypeConfiguration<Page>
    {
        public void Configure(EntityTypeBuilder<Page> builder)
        {
            builder.ToTable("Pages", table => table.HasCheckConstraint(
                "CK_Pages_Type_Content",
                "([Type] IN ('SYSTEM', 'CUSTOM')) AND (([Type] = 'SYSTEM' AND [SystemKey] IS NOT NULL AND [Content] IS NULL) OR ([Type] = 'CUSTOM' AND [SystemKey] IS NULL AND [Content] IS NOT NULL))"));
            builder.Property(p => p.Slug).IsRequired().HasMaxLength(100);
            builder.Property(p => p.Title).IsRequired().HasMaxLength(150);
            builder.Property(p => p.Type).IsRequired().HasMaxLength(10).HasDefaultValue("CUSTOM");
            builder.Property(p => p.SystemKey).HasMaxLength(80);
            builder.Property(p => p.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(p => p.MetaTitle).HasMaxLength(200);
            builder.Property(p => p.MetaDescription).HasMaxLength(320);
            builder.Property(p => p.MetaKeywords).HasMaxLength(500);
            builder.Property(p => p.RowVersion).IsRowVersion();
            builder.HasIndex(p => p.Slug).IsUnique();
            builder.HasIndex(p => p.SystemKey).IsUnique().HasFilter("[SystemKey] IS NOT NULL");
            builder.HasIndex(p => new { p.Type, p.IsActive });
        }
    }
}