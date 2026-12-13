using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthMeasurements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HealthMeasurements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BabyProfileId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    MeasuredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(4,1)", precision: 4, scale: 1, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthMeasurements", x => x.Id);
                    table.CheckConstraint("CK_HealthMeasurement_Value", "(\"Kind\" = 1 AND \"Value\" BETWEEN 0 AND 100) OR (\"Kind\" = 2 AND \"Value\" BETWEEN 0.1 AND 300)");
                    table.ForeignKey(
                        name: "FK_HealthMeasurements_BabyProfiles_BabyProfileId",
                        column: x => x.BabyProfileId,
                        principalTable: "BabyProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HealthMeasurements_BabyProfileId_Kind_MeasuredAt",
                table: "HealthMeasurements",
                columns: new[] { "BabyProfileId", "Kind", "MeasuredAt" });

            migrationBuilder.Sql("""
                INSERT INTO "HealthMeasurements" ("Id", "BabyProfileId", "Kind", "MeasuredAt", "Value", "Revision")
                SELECT "Id", "BabyProfileId", 1, "StartedAt", "TemperatureCelsius", 0
                FROM "FeedingSessions"
                WHERE "TemperatureCelsius" IS NOT NULL AND "CompletedAt" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HealthMeasurements");
        }
    }
}
