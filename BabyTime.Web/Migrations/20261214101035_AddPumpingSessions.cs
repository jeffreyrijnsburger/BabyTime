using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddPumpingSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PumpingSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BabyProfileId = table.Column<int>(type: "integer", nullable: false),
                    PumpedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DurationMinutes = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    LeftMl = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    RightMl = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PumpingSessions", x => x.Id);
                    table.CheckConstraint("CK_Pumping_Duration", "\"DurationMinutes\" IS NULL OR \"DurationMinutes\" BETWEEN 0 AND 1440");
                    table.CheckConstraint("CK_Pumping_Volumes", "(\"LeftMl\" IS NOT NULL OR \"RightMl\" IS NOT NULL) AND (\"LeftMl\" IS NULL OR \"LeftMl\" >= 0) AND (\"RightMl\" IS NULL OR \"RightMl\" >= 0)");
                    table.ForeignKey(
                        name: "FK_PumpingSessions_BabyProfiles_BabyProfileId",
                        column: x => x.BabyProfileId,
                        principalTable: "BabyProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PumpingSessions_BabyProfileId_PumpedAt",
                table: "PumpingSessions",
                columns: new[] { "BabyProfileId", "PumpedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PumpingSessions");
        }
    }
}
