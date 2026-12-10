using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.SecurityModels;

namespace Shop_API.Data.Configuration.SecurityConfigurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.TargetType).HasConversion<int>();

            builder.Property(a => a.ActorName).HasMaxLength(200);

            builder.Property(a => a.TargetName).HasMaxLength(200);

            builder.Property(a => a.Action).IsRequired().HasMaxLength(50);

            builder.Property(a => a.Summary).IsRequired().HasMaxLength(500);

            builder.Property(a => a.IpAddress).HasMaxLength(45);

            builder.HasIndex(a => a.OccurredAt);

            builder.HasIndex(a => new { a.TargetType, a.TargetId, a.OccurredAt });

            builder.HasIndex(a => new { a.ActorUserId, a.OccurredAt });
        }
    }
}
