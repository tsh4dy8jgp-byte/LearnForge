using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LearnForge.Api.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class NetworkCoursesPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Evidence_AttemptId_QuestionId",
                table: "Evidence");

            migrationBuilder.AddColumn<string>(
                name: "PartId",
                table: "Evidence",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Runs",
                table: "Evidence",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Runs",
                table: "Attempts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Designs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    PackId = table.Column<string>(type: "text", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    DesignJson = table.Column<string>(type: "text", nullable: false),
                    Hash = table.Column<string>(type: "text", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Designs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Evidence_AttemptId_QuestionId_PartId",
                table: "Evidence",
                columns: new[] { "AttemptId", "QuestionId", "PartId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Designs_PackId_Revision",
                table: "Designs",
                columns: new[] { "PackId", "Revision" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Evidence_AttemptId_QuestionId_PartId",
                table: "Evidence");

            migrationBuilder.DropColumn(
                name: "PartId",
                table: "Evidence");

            migrationBuilder.DropColumn(
                name: "Runs",
                table: "Evidence");

            migrationBuilder.DropColumn(
                name: "Runs",
                table: "Attempts");

            migrationBuilder.CreateIndex(
                name: "IX_Evidence_AttemptId_QuestionId",
                table: "Evidence",
                columns: new[] { "AttemptId", "QuestionId" },
                unique: true);
        }
    }
}
