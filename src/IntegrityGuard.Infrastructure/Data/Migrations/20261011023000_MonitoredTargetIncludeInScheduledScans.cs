using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261011023000_MonitoredTargetIncludeInScheduledScans")]
public partial class MonitoredTargetIncludeInScheduledScans : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IncludeInScheduledScans",
            table: "MonitoredTargets",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IncludeInScheduledScans", table: "MonitoredTargets");
    }
}
