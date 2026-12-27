using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LearnForge.Api.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class LessonActivitiesPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Confidence",
                table: "Evidence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InlineQuestionId",
                table: "Attempts",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attempts_UserId_PackId_InlineQuestionId",
                table: "Attempts",
                columns: new[] { "UserId", "PackId", "InlineQuestionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attempts_UserId_PackId_InlineQuestionId",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "Confidence",
                table: "Evidence");

            migrationBuilder.DropColumn(
                name: "InlineQuestionId",
                table: "Attempts");
        }
    }
}
