using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedingFluidBalance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RecordedSides",
                table: "FeedingSessions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Stool",
                table: "FeedingSessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TemperatureCelsius",
                table: "FeedingSessions",
                type: "numeric(4,1)",
                precision: 4,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Urine",
                table: "FeedingSessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecordedSides",
                table: "FeedingSessions");

            migrationBuilder.DropColumn(
                name: "Stool",
                table: "FeedingSessions");

            migrationBuilder.DropColumn(
                name: "TemperatureCelsius",
                table: "FeedingSessions");

            migrationBuilder.DropColumn(
                name: "Urine",
                table: "FeedingSessions");
        }
    }
}
