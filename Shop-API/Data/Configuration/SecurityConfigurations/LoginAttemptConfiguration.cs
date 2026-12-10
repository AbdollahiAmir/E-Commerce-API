using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.SecurityModels;

namespace Shop_API.Data.Configuration.SecurityConfigurations
{
    public class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
    {
        public void Configure(EntityTypeBuilder<LoginAttempt> builder)
        {
            builder.ToTable("LoginAttempts");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Outcome).HasConversion<int>();

            builder.Property(a => a.PhoneNumber).IsRequired().HasMaxLength(20);

            builder.Property(a => a.IpAddress).HasMaxLength(45);

            builder.Property(a => a.UserAgent).HasMaxLength(300);

            builder.HasIndex(a => a.OccurredAt);

            builder.HasIndex(a => new { a.UserId, a.OccurredAt });

            builder.HasIndex(a => new { a.PhoneNumber, a.OccurredAt });

            builder.HasIndex(a => new { a.IpAddress, a.OccurredAt });
        }
    }
}
