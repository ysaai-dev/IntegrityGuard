using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrityGuard.Infrastructure.Data.Migrations;

[DbContext(typeof(IntegrityGuardDbContext))]
[Migration("20261025170000_GitHubPrivateAccess")]
public class GitHubPrivateAccess : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("IsPrivate", "GitHubSourceProfiles", type: "INTEGER", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<string>("ProtectedAccessToken", "GitHubSourceProfiles", type: "TEXT", nullable: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("ProtectedAccessToken", "GitHubSourceProfiles");
        migrationBuilder.DropColumn("IsPrivate", "GitHubSourceProfiles");
    }
}
