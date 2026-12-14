using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Configuration.PageConfigurations
{
    public class StaticPageSlotConfiguration : IEntityTypeConfiguration<StaticPageSlot>
    {
        public void Configure(EntityTypeBuilder<StaticPageSlot> builder)
        {
            builder.ToTable("StaticPageSlots");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.PageKey).IsRequired().HasMaxLength(50);

            builder.Property(s => s.SlotKey).IsRequired().HasMaxLength(80);

            builder.Property(s => s.Type).IsRequired().HasConversion<string>().HasMaxLength(20);

            builder.Property(s => s.Text).HasMaxLength(2000);

            builder.Property(s => s.Url).HasMaxLength(500);

            builder.Property(s => s.Alt).HasMaxLength(200);

            builder.HasIndex(s => new { s.PageKey, s.SlotKey }).IsUnique();

            builder.HasOne(s => s.Media)
                .WithMany(m => m.StaticPageSlots)
                .HasForeignKey(s => s.MediaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
