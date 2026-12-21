using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.SettingModels;
using Shop_API.Models.SiteModels;

namespace Shop_API.Data.Configuration.SiteConfigurations
{
    public class SiteAppearanceConfiguration : IEntityTypeConfiguration<SiteAppearance>
    {
        public void Configure(EntityTypeBuilder<SiteAppearance> builder)
        {
            builder.ToTable("SiteAppearance", table =>
                table.HasCheckConstraint("CK_SiteAppearance_Singleton", "[Id] = 1"));

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Id).ValueGeneratedNever();

            builder.Property(s => s.LogoAlt).HasMaxLength(200);

            builder.Property(s => s.LightColors).IsRequired();

            builder.Property(s => s.DarkColors).IsRequired();

            builder.Property(s => s.EnamadId).HasMaxLength(20);

            builder.Property(s => s.EnamadAuthCode).HasMaxLength(100);

            builder.Property(s => s.EnamadVerificationCode).HasMaxLength(50);

            builder.HasOne(s => s.LogoMedia)
                .WithMany(m => m.SiteLogos)
                .HasForeignKey(s => s.LogoMediaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.FaviconMedia)
                .WithMany(m => m.SiteFavicons)
                .HasForeignKey(s => s.FaviconMediaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(s => s.RowVersion).IsRowVersion();
        }
    }
}