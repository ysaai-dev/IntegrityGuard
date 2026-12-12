using IntegrityGuard.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Data;

public sealed class IntegrityGuardDbContext(DbContextOptions<IntegrityGuardDbContext> options) : DbContext(options)
{
    public DbSet<MonitoredTarget> MonitoredTargets => Set<MonitoredTarget>();
    public DbSet<ExclusionPattern> ExclusionPatterns => Set<ExclusionPattern>();
    public DbSet<Baseline> Baselines => Set<Baseline>();
    public DbSet<BaselineFile> BaselineFiles => Set<BaselineFile>();
    public DbSet<Scan> Scans => Set<Scan>();
    public DbSet<FileChange> FileChanges => Set<FileChange>();
    public DbSet<VulnerabilityFinding> VulnerabilityFindings => Set<VulnerabilityFinding>();
    public DbSet<FindingRemediationHistoryEntry> FindingRemediationHistory => Set<FindingRemediationHistoryEntry>();
    public DbSet<RestoreOperation> RestoreOperations => Set<RestoreOperation>();
    public DbSet<RestoreOperationItem> RestoreOperationItems => Set<RestoreOperationItem>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();
    public DbSet<OperationJob> OperationJobs => Set<OperationJob>();
    public DbSet<ScanError> ScanErrors => Set<ScanError>();
    public DbSet<FtpConnectionProfile> FtpConnectionProfiles => Set<FtpConnectionProfile>();
    public DbSet<GitHubSourceProfile> GitHubSourceProfiles => Set<GitHubSourceProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FtpConnectionProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Host).HasMaxLength(512).IsRequired();
            entity.Property(e => e.Username).HasMaxLength(256).IsRequired();
            entity.Property(e => e.ProtectedPassword).HasMaxLength(4096);
            entity.Property(e => e.DownloadExclusions).HasMaxLength(4096);
            entity.HasIndex(e => e.Name);
        });

        modelBuilder.Entity<GitHubSourceProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(256).IsRequired();
            entity.Property(e => e.RepositoryUrl).HasMaxLength(1024).IsRequired();
            entity.Property(e => e.Branch).HasMaxLength(256).IsRequired();
            entity.Property(e => e.DownloadExclusions).HasMaxLength(4096);
            entity.HasIndex(e => e.Name);
        });

        modelBuilder.Entity<MonitoredTarget>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(256).IsRequired();
            entity.Property(e => e.RootPath).HasMaxLength(1024).IsRequired();
            entity.Property(e => e.FtpRemoteRootPath).HasMaxLength(1024);
            entity.HasIndex(e => e.RootPath);
            entity.HasOne(e => e.FtpProfile)
                .WithMany(p => p.MonitoredTargets)
                .HasForeignKey(e => e.FtpProfileId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.GitHubProfile)
                .WithMany(p => p.MonitoredTargets)
                .HasForeignKey(e => e.GitHubProfileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ExclusionPattern>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Pattern).HasMaxLength(512).IsRequired();
            entity.HasOne(e => e.MonitoredTarget)
                .WithMany(t => t.ExclusionPatterns)
                .HasForeignKey(e => e.MonitoredTargetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Baseline>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Description).HasMaxLength(512);
            entity.Property(e => e.ManifestHash).HasMaxLength(128);
            entity.HasOne(e => e.MonitoredTarget)
                .WithMany(t => t.Baselines)
                .HasForeignKey(e => e.MonitoredTargetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BaselineFile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RelativePath).HasMaxLength(1024).IsRequired();
            entity.Property(e => e.FileName).HasMaxLength(512).IsRequired();
            entity.Property(e => e.Extension).HasMaxLength(64);
            entity.Property(e => e.Sha256Hash).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => new { e.BaselineId, e.RelativePath }).IsUnique();
            entity.HasOne(e => e.Baseline)
                .WithMany(b => b.Files)
                .HasForeignKey(e => e.BaselineId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Scan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.MonitoredTarget)
                .WithMany(t => t.Scans)
                .HasForeignKey(e => e.MonitoredTargetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Baseline)
                .WithMany(b => b.Scans)
                .HasForeignKey(e => e.BaselineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FileChange>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RelativePath).HasMaxLength(1024).IsRequired();
            entity.HasIndex(e => new { e.ScanId, e.RelativePath });
            entity.HasOne(e => e.Scan)
                .WithMany(s => s.FileChanges)
                .HasForeignKey(e => e.ScanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FindingRemediationHistoryEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AppliedBy).HasMaxLength(256).IsRequired();
            entity.Property(e => e.TargetName).HasMaxLength(256).IsRequired();
            entity.Property(e => e.TargetRootPath).HasMaxLength(1024);
            entity.Property(e => e.Scanner).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RuleId).HasMaxLength(256).IsRequired();
            entity.Property(e => e.RelativePath).HasMaxLength(1024).IsRequired();
            entity.Property(e => e.RemediationKind).HasMaxLength(64).IsRequired();
            entity.Property(e => e.Message).HasMaxLength(2048).IsRequired();
            entity.Property(e => e.BackupDirectory).HasMaxLength(1024);
            entity.HasIndex(e => e.AppliedUtc);
        });

        modelBuilder.Entity<VulnerabilityFinding>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Scanner).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RuleId).HasMaxLength(256);
            entity.Property(e => e.Title).HasMaxLength(512);
            entity.Property(e => e.RelativePath).HasMaxLength(1024);
            entity.Property(e => e.Cve).HasMaxLength(64);
            entity.HasIndex(e => e.ScanId);
            entity.HasIndex(e => e.Severity);
            entity.HasIndex(e => e.Cve);
            entity.HasOne(e => e.Scan)
                .WithMany(s => s.VulnerabilityFindings)
                .HasForeignKey(e => e.ScanId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.CorrelatedFileChange)
                .WithMany()
                .HasForeignKey(e => e.CorrelatedFileChangeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RestoreOperation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RequestedBy).HasMaxLength(256);
            entity.HasOne(e => e.MonitoredTarget)
                .WithMany(t => t.RestoreOperations)
                .HasForeignKey(e => e.MonitoredTargetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Baseline)
                .WithMany(b => b.RestoreOperations)
                .HasForeignKey(e => e.BaselineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RestoreOperationItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RelativePath).HasMaxLength(1024).IsRequired();
            entity.HasOne(e => e.RestoreOperation)
                .WithMany(r => r.Items)
                .HasForeignKey(e => e.RestoreOperationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).HasMaxLength(128).IsRequired();
            entity.Property(e => e.Message).HasMaxLength(2048).IsRequired();
            entity.HasIndex(e => e.TimestampUtc);
        });

        modelBuilder.Entity<ApplicationSetting>(entity =>
        {
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(256);
        });

        modelBuilder.Entity<OperationJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CurrentFile).HasMaxLength(1024);
        });

        modelBuilder.Entity<ScanError>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RelativePath).HasMaxLength(1024);
            entity.Property(e => e.ErrorCode).HasMaxLength(64);
            entity.HasOne(e => e.Scan)
                .WithMany(s => s.ScanErrors)
                .HasForeignKey(e => e.ScanId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
