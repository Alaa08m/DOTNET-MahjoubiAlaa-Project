using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MahjoubiAlaa_MVC.Migrations;

public partial class JournalAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Compte", table: "AuditLogs", type: "nvarchar(256)", maxLength: 256, nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RoleUtilisateur", table: "AuditLogs", type: "nvarchar(32)", maxLength: 32, nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Date_AuditLogId", table: "AuditLogs", columns: new[] { "Date", "AuditLogId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_AuditLogs_Date_AuditLogId", table: "AuditLogs");
        migrationBuilder.DropColumn(name: "RoleUtilisateur", table: "AuditLogs");
        migrationBuilder.DropColumn(name: "Compte", table: "AuditLogs");
    }
}
