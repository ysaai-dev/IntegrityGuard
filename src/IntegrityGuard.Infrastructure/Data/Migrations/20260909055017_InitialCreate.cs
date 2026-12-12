using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IntegrityGuard.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationSettings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationSettings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "AuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EventType = table.Column<int>(type: "INTEGER", nullable: false),
                    EntityType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    EntityId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Message = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                    DetailsJson = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonitoredTargets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    RootPath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    StoreBaselineCopies = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastBaselineUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastScanUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonitoredTargets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OperationJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    MonitoredTargetId = table.Column<Guid>(type: "TEXT", nullable: true),
                    FilesDiscovered = table.Column<int>(type: "INTEGER", nullable: false),
                    FilesProcessed = table.Column<int>(type: "INTEGER", nullable: false),
                    CurrentFile = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: true),
                    StartedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    ErrorCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Baselines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MonitoredTargetId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    FileCount = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    ManifestHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ManifestPath = table.Column<string>(type: "TEXT", nullable: true),
                    StoragePath = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Baselines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Baselines_MonitoredTargets_MonitoredTargetId",
                        column: x => x.MonitoredTargetId,
                        principalTable: "MonitoredTargets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExclusionPatterns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MonitoredTargetId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Pattern = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExclusionPatterns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExclusionPatterns_MonitoredTargets_MonitoredTargetId",
                        column: x => x.MonitoredTargetId,
                        principalTable: "MonitoredTargets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BaselineFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    BaselineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    Extension = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Sha256Hash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Attributes = table.Column<string>(type: "TEXT", nullable: false),
                    Owner = table.Column<string>(type: "TEXT", nullable: false),
                    AccessControlFingerprint = table.Column<string>(type: "TEXT", nullable: false),
                    BackupStoragePath = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaselineFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BaselineFiles_Baselines_BaselineId",
                        column: x => x.BaselineId,
                        principalTable: "Baselines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RestoreOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MonitoredTargetId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BaselineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    FilesRequested = table.Column<int>(type: "INTEGER", nullable: false),
                    FilesRestored = table.Column<int>(type: "INTEGER", nullable: false),
                    RequestedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    RemoveAddedFiles = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestoreOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestoreOperations_Baselines_BaselineId",
                        column: x => x.BaselineId,
                        principalTable: "Baselines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RestoreOperations_MonitoredTargets_MonitoredTargetId",
                        column: x => x.MonitoredTargetId,
                        principalTable: "MonitoredTargets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Scans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MonitoredTargetId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BaselineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    AddedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ModifiedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    DeletedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    RenamedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    PermissionChangedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    UnchangedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    VulnerabilityCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Scans_Baselines_BaselineId",
                        column: x => x.BaselineId,
                        principalTable: "Baselines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Scans_MonitoredTargets_MonitoredTargetId",
                        column: x => x.MonitoredTargetId,
                        principalTable: "MonitoredTargets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RestoreOperationItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RestoreOperationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true),
                    VerifiedHash = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestoreOperationItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestoreOperationItems_RestoreOperations_RestoreOperationId",
                        column: x => x.RestoreOperationId,
                        principalTable: "RestoreOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FileChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    PreviousRelativePath = table.Column<string>(type: "TEXT", nullable: true),
                    ChangeType = table.Column<int>(type: "INTEGER", nullable: false),
                    BaselineHash = table.Column<string>(type: "TEXT", nullable: true),
                    CurrentHash = table.Column<string>(type: "TEXT", nullable: true),
                    BaselineSize = table.Column<long>(type: "INTEGER", nullable: true),
                    CurrentSize = table.Column<long>(type: "INTEGER", nullable: true),
                    BaselineModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CurrentModifiedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DiffText = table.Column<string>(type: "TEXT", nullable: true),
                    Severity = table.Column<int>(type: "INTEGER", nullable: false),
                    IsReviewed = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FileChanges_Scans_ScanId",
                        column: x => x.ScanId,
                        principalTable: "Scans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScanErrors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    ErrorCode = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanErrors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScanErrors_Scans_ScanId",
                        column: x => x.ScanId,
                        principalTable: "Scans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VulnerabilityFindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Scanner = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    RuleId = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Severity = table.Column<int>(type: "INTEGER", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                    LineNumber = table.Column<int>(type: "INTEGER", nullable: true),
                    PackageName = table.Column<string>(type: "TEXT", nullable: true),
                    InstalledVersion = table.Column<string>(type: "TEXT", nullable: true),
                    FixedVersion = table.Column<string>(type: "TEXT", nullable: true),
                    Cve = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Cwe = table.Column<string>(type: "TEXT", nullable: true),
                    CvssScore = table.Column<double>(type: "REAL", nullable: true),
                    Recommendation = table.Column<string>(type: "TEXT", nullable: true),
                    RawResultJson = table.Column<string>(type: "TEXT", nullable: true),
                    IsReviewed = table.Column<bool>(type: "INTEGER", nullable: false),
                    CorrelatedFileChangeId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VulnerabilityFindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VulnerabilityFindings_FileChanges_CorrelatedFileChangeId",
                        column: x => x.CorrelatedFileChangeId,
                        principalTable: "FileChanges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_VulnerabilityFindings_Scans_ScanId",
                        column: x => x.ScanId,
                        principalTable: "Scans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_TimestampUtc",
                table: "AuditEvents",
                column: "TimestampUtc");

            migrationBuilder.CreateIndex(
                name: "IX_BaselineFiles_BaselineId_RelativePath",
                table: "BaselineFiles",
                columns: new[] { "BaselineId", "RelativePath" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Baselines_MonitoredTargetId",
                table: "Baselines",
                column: "MonitoredTargetId");

            migrationBuilder.CreateIndex(
                name: "IX_ExclusionPatterns_MonitoredTargetId",
                table: "ExclusionPatterns",
                column: "MonitoredTargetId");

            migrationBuilder.CreateIndex(
                name: "IX_FileChanges_ScanId_RelativePath",
                table: "FileChanges",
                columns: new[] { "ScanId", "RelativePath" });

            migrationBuilder.CreateIndex(
                name: "IX_MonitoredTargets_RootPath",
                table: "MonitoredTargets",
                column: "RootPath");

            migrationBuilder.CreateIndex(
                name: "IX_RestoreOperationItems_RestoreOperationId",
                table: "RestoreOperationItems",
                column: "RestoreOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_RestoreOperations_BaselineId",
                table: "RestoreOperations",
                column: "BaselineId");

            migrationBuilder.CreateIndex(
                name: "IX_RestoreOperations_MonitoredTargetId",
                table: "RestoreOperations",
                column: "MonitoredTargetId");

            migrationBuilder.CreateIndex(
                name: "IX_ScanErrors_ScanId",
                table: "ScanErrors",
                column: "ScanId");

            migrationBuilder.CreateIndex(
                name: "IX_Scans_BaselineId",
                table: "Scans",
                column: "BaselineId");

            migrationBuilder.CreateIndex(
                name: "IX_Scans_MonitoredTargetId",
                table: "Scans",
                column: "MonitoredTargetId");

            migrationBuilder.CreateIndex(
                name: "IX_VulnerabilityFindings_CorrelatedFileChangeId",
                table: "VulnerabilityFindings",
                column: "CorrelatedFileChangeId");

            migrationBuilder.CreateIndex(
                name: "IX_VulnerabilityFindings_Cve",
                table: "VulnerabilityFindings",
                column: "Cve");

            migrationBuilder.CreateIndex(
                name: "IX_VulnerabilityFindings_ScanId",
                table: "VulnerabilityFindings",
                column: "ScanId");

            migrationBuilder.CreateIndex(
                name: "IX_VulnerabilityFindings_Severity",
                table: "VulnerabilityFindings",
                column: "Severity");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationSettings");

            migrationBuilder.DropTable(
                name: "AuditEvents");

            migrationBuilder.DropTable(
                name: "BaselineFiles");

            migrationBuilder.DropTable(
                name: "ExclusionPatterns");

            migrationBuilder.DropTable(
                name: "OperationJobs");

            migrationBuilder.DropTable(
                name: "RestoreOperationItems");

            migrationBuilder.DropTable(
                name: "ScanErrors");

            migrationBuilder.DropTable(
                name: "VulnerabilityFindings");

            migrationBuilder.DropTable(
                name: "RestoreOperations");

            migrationBuilder.DropTable(
                name: "FileChanges");

            migrationBuilder.DropTable(
                name: "Scans");

            migrationBuilder.DropTable(
                name: "Baselines");

            migrationBuilder.DropTable(
                name: "MonitoredTargets");
        }
    }
}
