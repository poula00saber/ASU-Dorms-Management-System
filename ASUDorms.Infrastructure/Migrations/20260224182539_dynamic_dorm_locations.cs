using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ASUDorms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class dynamic_dorm_locations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "BreakfastDinnerEndTime",
                table: "DormLocations",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "BreakfastDinnerStartTime",
                table: "DormLocations",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "LunchEndTime",
                table: "DormLocations",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "LunchStartTime",
                table: "DormLocations",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<decimal>(
                name: "MissedMealFeeAmount",
                table: "DormLocations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BreakfastDinnerEndTime",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "BreakfastDinnerStartTime",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "LunchEndTime",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "LunchStartTime",
                table: "DormLocations");

            migrationBuilder.DropColumn(
                name: "MissedMealFeeAmount",
                table: "DormLocations");
        }
    }
}
