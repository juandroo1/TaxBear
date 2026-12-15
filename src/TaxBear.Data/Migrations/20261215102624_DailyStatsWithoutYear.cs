using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaxBear.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyStatsWithoutYear : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_daily_stats",
                table: "daily_stats");

            migrationBuilder.DropColumn(
                name: "year",
                table: "daily_stats");

            migrationBuilder.AddPrimaryKey(
                name: "pk_daily_stats",
                table: "daily_stats",
                column: "day");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_daily_stats",
                table: "daily_stats");

            migrationBuilder.AddColumn<int>(
                name: "year",
                table: "daily_stats",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "pk_daily_stats",
                table: "daily_stats",
                columns: new[] { "day", "year" });
        }
    }
}
