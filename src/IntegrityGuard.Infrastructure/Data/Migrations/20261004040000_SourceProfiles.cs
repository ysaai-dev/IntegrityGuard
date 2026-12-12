using System;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261004040000_SourceProfiles")]
public partial class SourceProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FtpConnectionProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                Host = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                Port = table.Column<int>(type: "INTEGER", nullable: false),
                Username = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                ProtectedPassword = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                UsePassive = table.Column<bool>(type: "INTEGER", nullable: false),
                UseFtps = table.Column<bool>(type: "INTEGER", nullable: false),
                DownloadExclusions = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FtpConnectionProfiles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "GitHubSourceProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                RepositoryUrl = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                Branch = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                DownloadExclusions = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GitHubSourceProfiles", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FtpConnectionProfiles_Name",
            table: "FtpConnectionProfiles",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_GitHubSourceProfiles_Name",
            table: "GitHubSourceProfiles",
            column: "Name");

        migrationBuilder.AddColumn<Guid>(
            name: "FtpProfileId",
            table: "MonitoredTargets",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FtpRemoteRootPath",
            table: "MonitoredTargets",
            type: "TEXT",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "GitHubProfileId",
            table: "MonitoredTargets",
            type: "TEXT",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_MonitoredTargets_FtpProfileId",
            table: "MonitoredTargets",
            column: "FtpProfileId");

        migrationBuilder.CreateIndex(
            name: "IX_MonitoredTargets_GitHubProfileId",
            table: "MonitoredTargets",
            column: "GitHubProfileId");

        // SQLite cannot add FK constraints to an existing table via AddForeignKey; relationships are enforced by EF Core.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "FtpConnectionProfiles");
        migrationBuilder.DropTable(name: "GitHubSourceProfiles");

        migrationBuilder.DropIndex(name: "IX_MonitoredTargets_FtpProfileId", table: "MonitoredTargets");
        migrationBuilder.DropIndex(name: "IX_MonitoredTargets_GitHubProfileId", table: "MonitoredTargets");

        migrationBuilder.DropColumn(name: "FtpProfileId", table: "MonitoredTargets");
        migrationBuilder.DropColumn(name: "FtpRemoteRootPath", table: "MonitoredTargets");
        migrationBuilder.DropColumn(name: "GitHubProfileId", table: "MonitoredTargets");
    }
}
