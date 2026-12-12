using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BabyTime.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedingSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeedingSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BabyProfileId = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActiveSide = table.Column<int>(type: "integer", nullable: true),
                    LastSide = table.Column<int>(type: "integer", nullable: false),
                    SegmentStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LeftMilliseconds = table.Column<long>(type: "bigint", nullable: false),
                    RightMilliseconds = table.Column<long>(type: "bigint", nullable: false),
                    SpitUp = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "text", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedingSessions", x => x.Id);
                    table.CheckConstraint("CK_Feeding_Durations", "\"LeftMilliseconds\" >= 0 AND \"RightMilliseconds\" >= 0");
                    table.CheckConstraint("CK_Feeding_Timer", "(\"ActiveSide\" IS NULL AND \"SegmentStartedAt\" IS NULL) OR (\"ActiveSide\" IS NOT NULL AND \"SegmentStartedAt\" IS NOT NULL AND \"CompletedAt\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_FeedingSessions_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedingSessions_BabyProfiles_BabyProfileId",
                        column: x => x.BabyProfileId,
                        principalTable: "BabyProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedingSessions_BabyProfileId",
                table: "FeedingSessions",
                column: "BabyProfileId",
                unique: true,
                filter: "\"CompletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FeedingSessions_BabyProfileId_StartedAt",
                table: "FeedingSessions",
                columns: new[] { "BabyProfileId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedingSessions_CreatedByUserId",
                table: "FeedingSessions",
                column: "CreatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeedingSessions");
        }
    }
}
