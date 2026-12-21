using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Data.Configuration.BlogConfigurations
{
    public class BlogPostProductConfiguration : IEntityTypeConfiguration<BlogPostProduct>
    {
        public void Configure(EntityTypeBuilder<BlogPostProduct> builder)
        {
            builder.ToTable("BlogPostProducts");

            builder.HasKey(p => new { p.BlogPostId, p.ProductId });

            builder.HasOne(p => p.BlogPost)
                .WithMany(b => b.ProductLinks)
                .HasForeignKey(p => p.BlogPostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(p => p.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
