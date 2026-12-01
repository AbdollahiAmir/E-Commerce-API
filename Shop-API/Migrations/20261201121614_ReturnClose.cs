using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop_API.Migrations
{
    /// <inheritdoc />
    public partial class ReturnClose : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAt",
                table: "ReturnRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClosedByUserId",
                table: "ReturnRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequests_ClosedByUserId",
                table: "ReturnRequests",
                column: "ClosedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnRequests_Users_ClosedByUserId",
                table: "ReturnRequests",
                column: "ClosedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReturnRequests_Users_ClosedByUserId",
                table: "ReturnRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReturnRequests_ClosedByUserId",
                table: "ReturnRequests");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "ReturnRequests");

            migrationBuilder.DropColumn(
                name: "ClosedByUserId",
                table: "ReturnRequests");
        }
    }
}
