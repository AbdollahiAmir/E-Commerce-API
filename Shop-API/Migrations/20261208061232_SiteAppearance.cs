using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop_API.Migrations
{
    /// <inheritdoc />
    public partial class SiteAppearance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteAppearance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    LogoMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LogoAlt = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FaviconMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LightColors = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DarkColors = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EnamadId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EnamadAuthCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EnamadEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EnamadVerificationCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteAppearance", x => x.Id);
                    table.CheckConstraint("CK_SiteAppearance_Singleton", "[Id] = 1");
                    table.ForeignKey(
                        name: "FK_SiteAppearance_Media_FaviconMediaId",
                        column: x => x.FaviconMediaId,
                        principalTable: "Media",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SiteAppearance_Media_LogoMediaId",
                        column: x => x.LogoMediaId,
                        principalTable: "Media",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SiteAppearance_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteAppearance_FaviconMediaId",
                table: "SiteAppearance",
                column: "FaviconMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_SiteAppearance_LogoMediaId",
                table: "SiteAppearance",
                column: "LogoMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_SiteAppearance_UpdatedByUserId",
                table: "SiteAppearance",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteAppearance");
        }
    }
}
