using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.DashboardModels;

namespace Shop_API.Data.Configuration.DashboardConfigurations
{
    public class DashboardShortcutConfiguration : IEntityTypeConfiguration<DashboardShortcut>
    {
        public void Configure(EntityTypeBuilder<DashboardShortcut> builder)
        {
            builder.ToTable("DashboardShortcuts");

            builder.HasKey(s => new { s.UserId, s.ShortcutKey });

            builder.Property(s => s.ShortcutKey).IsRequired().HasMaxLength(64);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
