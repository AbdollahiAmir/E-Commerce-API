using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AuthModels;
using Shop_API.Models.ShippingModels;

namespace Shop_API.Data.Configuration.ShippingConfigurations
{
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
