using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop_API.Models.FileModels;

namespace Shop_API.Data.Configuration.FileConfigurations
{
    public class FileAssetConfiguration : IEntityTypeConfiguration<FileAsset>
    {
        public void Configure(EntityTypeBuilder<FileAsset> builder)
        {
            builder.ToTable("FileAssets", table =>
            {
                table.HasCheckConstraint("CK_FileAssets_Size", "[Size] > 0");

                table.HasCheckConstraint(
                    "CK_FileAssets_DeletionState",
                    "([IsDeleting] = 0 AND [DeletionRequestedAt] IS NULL) OR ([IsDeleting] = 1 AND [DeletionRequestedAt] IS NOT NULL)");

                table.HasCheckConstraint(
                    "CK_FileAssets_UploadState",
                    "([IsUploading] = 0 AND [UploadStartedAt] IS NULL) OR ([IsUploading] = 1 AND [UploadStartedAt] IS NOT NULL AND [IsDeleting] = 0 AND [DeletionRequestedAt] IS NULL)");
            });

            builder.HasKey(f => f.Id);

            builder.Property(f => f.Title).IsRequired().HasMaxLength(200);

            builder.Property(f => f.OriginalFileName).IsRequired().HasMaxLength(255);

            builder.Property(f => f.Extension).IsRequired().HasMaxLength(20);

            builder.Property(f => f.StorageKey).IsRequired().HasMaxLength(200);

            builder.HasIndex(f => f.StorageKey).IsUnique();

            builder.Property(f => f.ContentType).IsRequired().HasMaxLength(150);

            builder.Property(f => f.CreatedAt).IsRequired();

            builder.Property(f => f.IsUploading).HasDefaultValue(false).IsRequired();

            builder.Property(f => f.IsDeleting).HasDefaultValue(false).IsRequired();

            builder.Property(f => f.RowVersion).IsRowVersion();

            builder.HasIndex(f => f.CreatedAt);
        }
    }
}
