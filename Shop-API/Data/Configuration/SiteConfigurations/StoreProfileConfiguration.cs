using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.SettingModels;
using Shop_API.Models.SiteModels;

namespace Shop_API.Data.Configuration.SiteConfigurations
{
    public class StoreProfileConfiguration : IEntityTypeConfiguration<StoreProfile>
    {
        public void Configure(EntityTypeBuilder<StoreProfile> builder)
        {
            builder.ToTable("StoreProfile", table =>
                table.HasCheckConstraint("CK_StoreProfile_Singleton", "[Id] = 1"));

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Id).ValueGeneratedNever();

            builder.Property(s => s.Name).IsRequired().HasMaxLength(120);

            builder.Property(s => s.ShortName).HasMaxLength(40);

            builder.Property(s => s.Tagline).HasMaxLength(150);

            builder.Property(s => s.ShortDescription).HasMaxLength(300);

            builder.Property(s => s.Domain).HasMaxLength(253);

            builder.Property(s => s.Phone).HasMaxLength(30);

            builder.Property(s => s.Email).HasMaxLength(254);

            builder.Property(s => s.Address).HasMaxLength(500);

            builder.Property(s => s.ResponseHours).HasMaxLength(200);

            builder.Property(s => s.SocialLinks).IsRequired();

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(s => s.RowVersion).IsRowVersion();
        }
    }
}
