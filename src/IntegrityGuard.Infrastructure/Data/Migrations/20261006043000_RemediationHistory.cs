using System;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261006043000_RemediationHistory")]
public partial class RemediationHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FindingRemediationHistory",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                AppliedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                AppliedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                FindingId = table.Column<Guid>(type: "TEXT", nullable: true),
                ScanId = table.Column<Guid>(type: "TEXT", nullable: false),
                TargetName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                Scanner = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                RuleId = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                LineNumber = table.Column<int>(type: "INTEGER", nullable: true),
                RemediationKind = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Success = table.Column<bool>(type: "INTEGER", nullable: false),
                Message = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                BackupDirectory = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FindingRemediationHistory", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FindingRemediationHistory_AppliedUtc",
            table: "FindingRemediationHistory",
            column: "AppliedUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "FindingRemediationHistory");
    }
}
