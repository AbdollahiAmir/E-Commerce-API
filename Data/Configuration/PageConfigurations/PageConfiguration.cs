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

    public class PageImageConfiguration : IEntityTypeConfiguration<PageImage>
    {
        public void Configure(EntityTypeBuilder<PageImage> builder)
        {
            builder.ToTable("PageImages");

            builder.HasKey(i => new { i.PageId, i.MediaId });

            builder.HasOne(i => i.Page)
                .WithMany(p => p.Images)
                .HasForeignKey(i => i.PageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.Media)
                .WithMany(m => m.PageImages)
                .HasForeignKey(i => i.MediaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
    {
        public void Configure(EntityTypeBuilder<ContactMessage> builder)
        {
            builder.ToTable("ContactMessages");

            builder.Property(m => m.Name).IsRequired().HasMaxLength(100);

            builder.Property(m => m.PhoneNumber).HasMaxLength(20);

            builder.Property(m => m.Email).HasMaxLength(150);

            builder.Property(m => m.Subject).HasMaxLength(150);

            builder.Property(m => m.Message).IsRequired().HasMaxLength(2000);

            builder.Property(m => m.IpAddress).HasMaxLength(45);

            builder.Property(m => m.UserAgent).HasMaxLength(300);

            builder.HasIndex(m => new { m.IsRead, m.CreatedAt });
        }
    }
}
