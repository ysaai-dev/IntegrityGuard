using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261116120000_BaselineOptionalForSecurityScans")]
public partial class BaselineOptionalForSecurityScans : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>("BaselineId", "Scans", type: "TEXT", nullable: true,
            oldClrType: typeof(Guid), oldType: "TEXT");
        migrationBuilder.AlterColumn<Guid>("BaselineId", "RestoreOperations", type: "TEXT", nullable: true,
            oldClrType: typeof(Guid), oldType: "TEXT");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new NotSupportedException("Restore a pre-upgrade database backup to downgrade. Baseline-free security scans and quarantine history cannot be represented by the older schema.");
}
