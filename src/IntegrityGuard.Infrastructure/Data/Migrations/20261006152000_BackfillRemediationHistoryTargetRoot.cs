using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261006152000_BackfillRemediationHistoryTargetRoot")]
public partial class BackfillRemediationHistoryTargetRoot : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE FindingRemediationHistory
            SET TargetRootPath = (
                SELECT mt.RootPath
                FROM Scans s
                INNER JOIN MonitoredTargets mt ON s.MonitoredTargetId = mt.Id
                WHERE s.Id = FindingRemediationHistory.ScanId
            )
            WHERE TargetRootPath IS NULL OR TRIM(TargetRootPath) = '';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Data backfill — no rollback.
    }
}
