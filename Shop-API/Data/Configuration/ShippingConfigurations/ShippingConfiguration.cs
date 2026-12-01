using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.ShippingModels;

namespace Shop_API.Data.Configuration.ShippingConfigurations
{
    public class ProvinceConfiguration : IEntityTypeConfiguration<Province>
    {
        public void Configure(EntityTypeBuilder<Province> builder)
        {
            builder.ToTable("Provinces");

            builder.Property(p => p.Name).IsRequired().HasMaxLength(100);

            builder.HasIndex(p => p.Name).IsUnique();

            builder.Property(p => p.RowVersion).IsRowVersion();
        }
    }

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

    public class AddressConfiguration : IEntityTypeConfiguration<Address>
    {
        public void Configure(EntityTypeBuilder<Address> builder)
        {
            builder.ToTable("Addresses");

            builder.Property(a => a.ReceiverName).IsRequired().HasMaxLength(100);

            builder.Property(a => a.ReceiverPhone).IsRequired().HasMaxLength(11);

            builder.Property(a => a.PostalCode).IsRequired().HasMaxLength(10);

            builder.Property(a => a.Line).IsRequired().HasMaxLength(500);

            builder.HasIndex(a => a.UserId);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(a => a.City)
                .WithMany()
                .HasForeignKey(a => a.CityId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(a => a.RowVersion).IsRowVersion();
        }
    }
}
