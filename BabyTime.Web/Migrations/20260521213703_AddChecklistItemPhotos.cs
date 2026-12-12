using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddChecklistItemPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoFileName",
                table: "ChecklistItems",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "ChecklistItems",
                type: "character varying(260)",
                maxLength: 260,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoFileName",
                table: "ChecklistItems");

            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "ChecklistItems");
        }
    }
}
