using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AnalyticsModels;

namespace Shop_API.Data.Configuration.AnalyticsConfigurations
{
    public class PageViewStatConfiguration : IEntityTypeConfiguration<PageViewStat>
    {
        public void Configure(EntityTypeBuilder<PageViewStat> builder)
        {
            builder.ToTable("PageViewStats");

            builder.Property(s => s.Type).HasConversion<int>();

            builder.HasIndex(s => new { s.Date, s.Type, s.TargetId }).IsUnique();

            builder.HasIndex(s => new { s.Type, s.TargetId });
        }
    }
}
