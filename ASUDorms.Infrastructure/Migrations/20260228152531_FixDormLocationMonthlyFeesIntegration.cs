using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ASUDorms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixDormLocationMonthlyFeesIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DormLocationMonthlyFees");

            migrationBuilder.AddColumn<decimal>(
                name: "MonthlyFeeHotel",
                table: "DormLocations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MonthlyFeePremium",
                table: "DormLocations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MonthlyFeeRegular",
                table: "DormLocations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MonthlyFeeHotel",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MonthlyFeePremium",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MonthlyFeeRegular",
                table: "DormLocations");

            migrationBuilder.CreateTable(
                name: "DormLocationMonthlyFees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DormLocationId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DormTypeId = table.Column<int>(type: "int", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    MonthlyFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DormLocationMonthlyFees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DormLocationMonthlyFees_DormLocations_DormLocationId",
                        column: x => x.DormLocationId,
                        principalTable: "DormLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DormLocationMonthlyFees_DormLocation",
                table: "DormLocationMonthlyFees",
                column: "DormLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_DormLocationMonthlyFees_Unique",
                table: "DormLocationMonthlyFees",
                columns: new[] { "DormLocationId", "DormTypeId" },
                unique: true);
        }
    }
}
