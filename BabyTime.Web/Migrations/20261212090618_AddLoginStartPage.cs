using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddLoginStartPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LoginStartPage",
                table: "AspNetUsers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ThemeColor",
                table: "AspNetUsers",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LoginStartPage",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ThemeColor",
                table: "AspNetUsers");
        }
    }
}
