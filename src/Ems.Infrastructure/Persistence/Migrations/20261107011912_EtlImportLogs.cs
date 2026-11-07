using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// <c>dbo.ETL_ImportLogs</c>, the audit trail the SSIS hotel import writes as it loads each file: one row per CSV
    /// row, saying whether the hotel was inserted, skipped as a duplicate or rejected as incomplete.
    /// </summary>
    public partial class EtlImportLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ETL_ImportLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    HotelNameInserted = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true, collation: "Latin1_General_100_CI_AS"),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ETL_ImportLogs", x => x.Id);
                    table.CheckConstraint("CK_ETL_ImportLogs_Status", "[Status] IN ('Inserted', 'Skipped', 'Rejected')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ETL_ImportLogs_ProcessedAt",
                table: "ETL_ImportLogs",
                column: "ProcessedAt",
                descending: new bool[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ETL_ImportLogs");
        }
    }
}
