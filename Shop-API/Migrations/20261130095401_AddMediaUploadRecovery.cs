using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop_API.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaUploadRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsUploading",
                table: "Media",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "UploadStartedAt",
                table: "Media",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Media_UploadState",
                table: "Media",
                sql: "([IsUploading] = 0 AND [UploadStartedAt] IS NULL) OR ([IsUploading] = 1 AND [UploadStartedAt] IS NOT NULL AND [IsDeleting] = 0 AND [DeletionRequestedAt] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Media_UploadState",
                table: "Media");

            migrationBuilder.DropColumn(
                name: "IsUploading",
                table: "Media");

            migrationBuilder.DropColumn(
                name: "UploadStartedAt",
                table: "Media");
        }
    }
}
