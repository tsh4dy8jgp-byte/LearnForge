using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LearnForge.Api.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class LessonActivities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Confidence",
                table: "Evidence",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InlineQuestionId",
                table: "Attempts",
                type: "TEXT",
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
