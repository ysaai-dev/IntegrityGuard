using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261007153000_ScanLastSecurityScanUtc")]
public partial class ScanLastSecurityScanUtc : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "LastSecurityScanUtc",
            table: "Scans",
            type: "TEXT",
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE Scans
            SET LastSecurityScanUtc = CompletedUtc
            WHERE VulnerabilityCount > 0 AND CompletedUtc IS NOT NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "LastSecurityScanUtc", table: "Scans");
    }
}
