using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.ShippingModels;

namespace Shop_API.Data.Configuration.ShippingConfigurations
{
    public class CityConfiguration : IEntityTypeConfiguration<City>
    {
        public void Configure(EntityTypeBuilder<City> builder)
        {
            builder.ToTable("Cities", table => table.HasCheckConstraint("CK_Cities_ShippingCost", "[ShippingCost] >= 0"));

            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);

            builder.Property(c => c.ShippingCost).HasPrecision(18, 2);

            builder.HasIndex(c => new { c.ProvinceId, c.Name }).IsUnique();

            builder.HasOne(c => c.Province)
                .WithMany(p => p.Cities)
                .HasForeignKey(c => c.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(c => c.RowVersion).IsRowVersion();
        }
    }
}
