using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParticipantWebsitesAndIcons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CustomIconId",
                table: "Presenters",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DetectedIconId",
                table: "Presenters",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Presenters",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.AddColumn<Guid>(
                name: "CustomIconId",
                table: "Investors",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DetectedIconId",
                table: "Investors",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Investors",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.CreateTable(
                name: "CompanyIcons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", maxLength: 262144, nullable: false),
                    ContentType = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    SourceUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true, collation: "Latin1_General_100_CI_AS"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyIcons", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Presenters_CustomIconId",
                table: "Presenters",
                column: "CustomIconId");

            migrationBuilder.CreateIndex(
                name: "IX_Presenters_DetectedIconId",
                table: "Presenters",
                column: "DetectedIconId");

            migrationBuilder.CreateIndex(
                name: "IX_Investors_CustomIconId",
                table: "Investors",
                column: "CustomIconId");

            migrationBuilder.CreateIndex(
                name: "IX_Investors_DetectedIconId",
                table: "Investors",
                column: "DetectedIconId");

            migrationBuilder.AddForeignKey(
                name: "FK_Investors_CompanyIcons_CustomIconId",
                table: "Investors",
                column: "CustomIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Investors_CompanyIcons_DetectedIconId",
                table: "Investors",
                column: "DetectedIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Presenters_CompanyIcons_CustomIconId",
                table: "Presenters",
                column: "CustomIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Presenters_CompanyIcons_DetectedIconId",
                table: "Presenters",
                column: "DetectedIconId",
                principalTable: "CompanyIcons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Investors_CompanyIcons_CustomIconId",
                table: "Investors");

            migrationBuilder.DropForeignKey(
                name: "FK_Investors_CompanyIcons_DetectedIconId",
                table: "Investors");

            migrationBuilder.DropForeignKey(
                name: "FK_Presenters_CompanyIcons_CustomIconId",
                table: "Presenters");

            migrationBuilder.DropForeignKey(
                name: "FK_Presenters_CompanyIcons_DetectedIconId",
                table: "Presenters");

            migrationBuilder.DropTable(
                name: "CompanyIcons");

            migrationBuilder.DropIndex(
                name: "IX_Presenters_CustomIconId",
                table: "Presenters");

            migrationBuilder.DropIndex(
                name: "IX_Presenters_DetectedIconId",
                table: "Presenters");

            migrationBuilder.DropIndex(
                name: "IX_Investors_CustomIconId",
                table: "Investors");

            migrationBuilder.DropIndex(
                name: "IX_Investors_DetectedIconId",
                table: "Investors");

            migrationBuilder.DropColumn(
                name: "CustomIconId",
                table: "Presenters");

            migrationBuilder.DropColumn(
                name: "DetectedIconId",
                table: "Presenters");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Presenters");

            migrationBuilder.DropColumn(
                name: "CustomIconId",
                table: "Investors");

            migrationBuilder.DropColumn(
                name: "DetectedIconId",
                table: "Investors");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Investors");
        }
    }
}
