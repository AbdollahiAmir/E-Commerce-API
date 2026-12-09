using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop_API.Migrations
{
    /// <inheritdoc />
    public partial class AddFileManager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductFiles_ProductId",
                table: "ProductFiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductFiles_Source",
                table: "ProductFiles");

            migrationBuilder.DropColumn(
                name: "FileName",
                table: "ProductFiles");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "ProductFiles");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                table: "ProductFiles");

            migrationBuilder.AddColumn<Guid>(
                name: "FileAssetId",
                table: "ProductFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FileAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsUploading = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    UploadStartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleting = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletionRequestedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileAssets", x => x.Id);
                    table.CheckConstraint("CK_FileAssets_DeletionState", "([IsDeleting] = 0 AND [DeletionRequestedAt] IS NULL) OR ([IsDeleting] = 1 AND [DeletionRequestedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_FileAssets_Size", "[Size] > 0");
                    table.CheckConstraint("CK_FileAssets_UploadState", "([IsUploading] = 0 AND [UploadStartedAt] IS NULL) OR ([IsUploading] = 1 AND [UploadStartedAt] IS NOT NULL AND [IsDeleting] = 0 AND [DeletionRequestedAt] IS NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductFiles_FileAssetId",
                table: "ProductFiles",
                column: "FileAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductFiles_ProductId_FileAssetId",
                table: "ProductFiles",
                columns: new[] { "ProductId", "FileAssetId" },
                unique: true,
                filter: "[FileAssetId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductFiles_Source",
                table: "ProductFiles",
                sql: "([FileAssetId] IS NOT NULL AND [ExternalUrl] IS NULL) OR ([FileAssetId] IS NULL AND [ExternalUrl] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_FileAssets_CreatedAt",
                table: "FileAssets",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_FileAssets_StorageKey",
                table: "FileAssets",
                column: "StorageKey",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductFiles_FileAssets_FileAssetId",
                table: "ProductFiles",
                column: "FileAssetId",
                principalTable: "FileAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductFiles_FileAssets_FileAssetId",
                table: "ProductFiles");

            migrationBuilder.DropTable(
                name: "FileAssets");

            migrationBuilder.DropIndex(
                name: "IX_ProductFiles_FileAssetId",
                table: "ProductFiles");

            migrationBuilder.DropIndex(
                name: "IX_ProductFiles_ProductId_FileAssetId",
                table: "ProductFiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductFiles_Source",
                table: "ProductFiles");

            migrationBuilder.DropColumn(
                name: "FileAssetId",
                table: "ProductFiles");

            migrationBuilder.AddColumn<string>(
                name: "FileName",
                table: "ProductFiles",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Size",
                table: "ProductFiles",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                table: "ProductFiles",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductFiles_ProductId",
                table: "ProductFiles",
                column: "ProductId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductFiles_Source",
                table: "ProductFiles",
                sql: "([StorageKey] IS NOT NULL AND [ExternalUrl] IS NULL) OR ([StorageKey] IS NULL AND [ExternalUrl] IS NOT NULL)");
        }
    }
}
