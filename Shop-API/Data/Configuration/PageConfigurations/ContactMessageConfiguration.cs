using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Configuration.PageConfigurations
{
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
