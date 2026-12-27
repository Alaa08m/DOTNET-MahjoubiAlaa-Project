using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MahjoubiAlaa_MVC.Migrations
{
    /// <inheritdoc />
    public partial class RendezVousIndexSimple : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RendezVous_PsychiatreId_DateHeure",
                table: "RendezVous");

            migrationBuilder.CreateIndex(
                name: "IX_RendezVous_PsychiatreId_DateHeure",
                table: "RendezVous",
                columns: new[] { "PsychiatreId", "DateHeure" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RendezVous_PsychiatreId_DateHeure",
                table: "RendezVous");

            migrationBuilder.CreateIndex(
                name: "IX_RendezVous_PsychiatreId_DateHeure",
                table: "RendezVous",
                columns: new[] { "PsychiatreId", "DateHeure" },
                unique: true);
        }
    }
}
