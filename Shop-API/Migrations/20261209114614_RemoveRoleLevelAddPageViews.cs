using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop_API.Migrations
{
    /// <inheritdoc />
    public partial class RemoveRoleLevelAddPageViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Roles_Level",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Roles");

            migrationBuilder.CreateTable(
                name: "PageViewStats",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    TargetId = table.Column<int>(type: "int", nullable: false),
                    Views = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageViewStats", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PageViewStats_Date_Type_TargetId",
                table: "PageViewStats",
                columns: new[] { "Date", "Type", "TargetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PageViewStats_Type_TargetId",
                table: "PageViewStats",
                columns: new[] { "Type", "TargetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PageViewStats");

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "Roles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Roles_Level",
                table: "Roles",
                sql: "[Level] >= 0");
        }
    }
}
