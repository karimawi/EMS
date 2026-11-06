using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HotelWebsitesAndIcons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CustomIconId",
                table: "Hotels",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DetectedIconId",
                table: "Hotels",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Hotels",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.CreateIndex(
                name: "IX_Hotels_CustomIconId",
                table: "Hotels",
                column: "CustomIconId");

            migrationBuilder.CreateIndex(
                name: "IX_Hotels_DetectedIconId",
                table: "Hotels",
                column: "DetectedIconId");

            migrationBuilder.AddForeignKey(
                name: "FK_Hotels_CompanyIcons_CustomIconId",
                table: "Hotels",
                column: "CustomIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Hotels_CompanyIcons_DetectedIconId",
                table: "Hotels",
                column: "DetectedIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Hotels_CompanyIcons_CustomIconId",
                table: "Hotels");

            migrationBuilder.DropForeignKey(
                name: "FK_Hotels_CompanyIcons_DetectedIconId",
                table: "Hotels");

            migrationBuilder.DropIndex(
                name: "IX_Hotels_CustomIconId",
                table: "Hotels");

            migrationBuilder.DropIndex(
                name: "IX_Hotels_DetectedIconId",
                table: "Hotels");

            migrationBuilder.DropColumn(
                name: "CustomIconId",
                table: "Hotels");

            migrationBuilder.DropColumn(
                name: "DetectedIconId",
                table: "Hotels");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Hotels");
        }
    }
}
