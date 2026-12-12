using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261128090000_FixHistoryRecheckOutcome")]
public sealed class FixHistoryRecheckOutcome : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<int>("RecheckOutcome", "FindingRemediationHistory", type: "INTEGER", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql("ALTER TABLE FindingRemediationHistory DROP COLUMN RecheckOutcome;");
}
