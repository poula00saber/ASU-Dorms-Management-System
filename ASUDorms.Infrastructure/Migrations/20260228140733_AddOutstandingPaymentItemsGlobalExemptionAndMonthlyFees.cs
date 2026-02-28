using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ASUDorms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOutstandingPaymentItemsGlobalExemptionAndMonthlyFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "GlobalExemptionEndDate",
                table: "DormLocations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GlobalExemptionStartDate",
                table: "DormLocations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasGlobalExemption",
                table: "DormLocations",
                type: "bit",
                nullable: false,
                defaultValue: false);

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

            migrationBuilder.CreateTable(
                name: "OutstandingPaymentItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DormLocationId = table.Column<int>(type: "int", nullable: false),
                    StudentNationalId = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    StudentId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MissedMealsCount = table.Column<int>(type: "int", nullable: true),
                    PeriodReference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutstandingPaymentItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OutstandingPaymentItems_DormLocations_DormLocationId",
                        column: x => x.DormLocationId,
                        principalTable: "DormLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OutstandingPaymentItems_Students_StudentNationalId",
                        column: x => x.StudentNationalId,
                        principalTable: "Students",
                        principalColumn: "NationalId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutstandingPaymentItems_DormLocation",
                table: "OutstandingPaymentItems",
                column: "DormLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_OutstandingPaymentItems_Student",
                table: "OutstandingPaymentItems",
                column: "StudentNationalId");

            migrationBuilder.CreateIndex(
                name: "IX_OutstandingPaymentItems_Student_Reason_IsPaid",
                table: "OutstandingPaymentItems",
                columns: new[] { "StudentNationalId", "Reason", "IsPaid" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OutstandingPaymentItems");

            migrationBuilder.DropColumn(
                name: "GlobalExemptionEndDate",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "GlobalExemptionStartDate",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "HasGlobalExemption",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MonthlyFeeHotel",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MonthlyFeePremium",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MonthlyFeeRegular",
                table: "DormLocations");
        }
    }
}
