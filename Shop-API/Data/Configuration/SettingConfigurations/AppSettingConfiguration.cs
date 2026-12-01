using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.SettingModels;

namespace Shop_API.Data.Configuration.SettingConfigurations
{
    public class AppSettingConfiguration : IEntityTypeConfiguration<AppSetting>
    {
        public void Configure(EntityTypeBuilder<AppSetting> builder)
        {
            builder.ToTable("AppSettings");

            builder.HasKey(s => s.Key);

            builder.Property(s => s.Key).HasMaxLength(100);

            builder.Property(s => s.Value).IsRequired().HasMaxLength(500);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}