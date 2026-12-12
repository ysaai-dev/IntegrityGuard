using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Domain.Enums;
using Microsoft.Extensions.Options;
namespace IntegrityGuard.Infrastructure.Services;

public sealed class AiProposalApplyPlan
{
    public Guid Id {get;}=Guid.NewGuid();
    public string Root {get;}
    public string RelativePath {get;}
    public string BackupPath {get;}
    public string BeforeFingerprint {get;}
    public string AfterFingerprint {get;}
    internal byte[] Before {get;}
    internal byte[] After {get;}
    internal AiProposalApplyPlan(string root,string relative,string backupRoot,byte[] before,byte[] after)
    {
        Root=root;RelativePath=relative;Before=before;After=after;
        BackupPath=Path.Combine(backupRoot,"yAI-"+Id.ToString("N"),relative);
        BeforeFingerprint=Convert.ToHexString(SHA256.HashData(before));AfterFingerprint=Convert.ToHexString(SHA256.HashData(after));
    }
}
public sealed record AiProposalApplyResult(string BackupPath,string Fingerprint,string? AuditWarning=null);

/// <summary>Applies one explicitly confirmed, exact edit under an exclusive file lock, after a durable backup.</summary>
public sealed class AiProposalApplyService
{
    private readonly IOptions<IntegrityGuardOptions> options;
    private readonly IAuditService audit;
    private readonly Action<Stream,byte[]> writeCandidate;
    public AiProposalApplyService(IOptions<IntegrityGuardOptions> options,IAuditService audit):this(options,audit,(stream,bytes)=>stream.Write(bytes)){}
    internal AiProposalApplyService(IOptions<IntegrityGuardOptions> options,IAuditService audit,Action<Stream,byte[]> writer)
    {this.options=options;this.audit=audit;writeCandidate=writer;}
    public AiProposalApplyPlan Prepare(string root,string relative,int? line,string expectedFingerprint,AiCodeProposalReview review)
    {
        if(review.NeedsCompletion || review.ProposedCode.Length is 0 or >72000 || review.ValidationChecks.Any(c=>c.Status==AiCodeCheckStatus.Failed)
            || review.ValidationChecks.Count(c=>c.Kind==AiCodeCheckKind.SourceIntegrity)!=1 || review.ValidationChecks.Count(c=>c.Kind==AiCodeCheckKind.SourceIntegrity && c.Status==AiCodeCheckStatus.Passed)!=1)
            throw new InvalidDataException("Only a complete proposal with an approved source check and no known failed checks can be applied. Revise this proposal first.");
        if(AiCodeGeneration.KnownDefect(review.ProposedCode,review.OriginalExcerpt) is { } defect)throw new InvalidDataException(defect);
        root=Path.GetFullPath(root);
        if(Fingerprint(root,relative,line)!=expectedFingerprint)throw new InvalidDataException("The file changed after attachment. Update attached code and review a fresh proposal.");
        var before=File.ReadAllBytes(Path.Combine(root,relative));
        if(Convert.ToHexString(SHA256.HashData(before))!=expectedFingerprint)throw new InvalidDataException("The file changed while preparing the edit. No change was applied.");
        var encoding=new UTF8Encoding(false,true);var text=encoding.GetString(before);var bom=text.StartsWith('\uFEFF');if(bom)text=text[1..];
        var original=AiCodeGeneration.ExtractCode(review.OriginalExcerpt).Code.TrimEnd('\r','\n').Replace("\r\n","\n");
        var replacement=review.ProposedCode.TrimEnd('\r','\n').Replace("\r\n","\n");
        if(text.Contains("\r\n")){original=original.Replace("\n","\r\n");replacement=replacement.Replace("\n","\r\n");}
        var changed=AiFocusedEdits.Apply(text,[new(original,replacement)]);
        if(Remediation.DependencyUpgradeSafety.CandidateDefect(relative,text,changed) is {} dependencyDefect)
            throw new InvalidDataException(dependencyDefect);
        var payload=encoding.GetBytes(changed);var after=bom?new byte[]{239,187,191}.Concat(payload).ToArray():payload;
        if(after.Length>1024*1024)throw new InvalidDataException("The proposed file is too large to apply.");
        var backupRoot=Path.GetFullPath(Path.Combine(options.Value.DataDirectory,"RemediationBackups"));
        var relBackup=Path.GetRelativePath(root,backupRoot);
        if(relBackup!=".." && !relBackup.StartsWith(".."+Path.DirectorySeparatorChar) && !Path.IsPathRooted(relBackup))throw new InvalidDataException("The backup location must be outside the monitored folder. Review the application data location.");
        return new(root,relative,backupRoot,before,after);
    }
    public async Task<AiProposalApplyResult> ApplyAsync(AiProposalApplyPlan plan,CancellationToken cancellationToken=default)
    {
        try {await Task.Run(()=>ApplyLocked(plan,cancellationToken),cancellationToken);}
        catch
        {
            try{await audit.RecordAsync(AuditEventType.RemediationFailed,"AiProposal",plan.Id,"Confirmed AI proposal could not be applied.",JsonSerializer.Serialize(new {plan.RelativePath,plan.BackupPath}),CancellationToken.None);}catch{}
            throw;
        }
        string? warning=null;
        try{await audit.RecordAsync(AuditEventType.RemediationApplied,"AiProposal",plan.Id,"User-confirmed AI proposal applied; scanner verification remains pending.",JsonSerializer.Serialize(new {plan.Root,plan.RelativePath,plan.BackupPath,plan.BeforeFingerprint,plan.AfterFingerprint}),CancellationToken.None);}
        catch{warning="The file was applied and backed up, but the audit entry could not be saved.";}
        return new(plan.BackupPath,plan.AfterFingerprint,warning);
    }
    private void ApplyLocked(AiProposalApplyPlan plan,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(Fingerprint(plan.Root,plan.RelativePath,null)!=plan.BeforeFingerprint)throw new InvalidDataException("The file changed while you reviewed the confirmation. No change was applied.");
        var full=Path.GetFullPath(Path.Combine(plan.Root,plan.RelativePath));
        using var file=new FileStream(full,FileMode.Open,FileAccess.ReadWrite,FileShare.None);
        if(file.Length!=plan.Before.Length)throw new InvalidDataException("The file changed. No change was applied.");
        var current=new byte[plan.Before.Length];file.ReadExactly(current);
        if(!current.SequenceEqual(plan.Before))throw new InvalidDataException("The file changed. No change was applied.");
        CheckLinks(full);
        if(OperatingSystem.IsWindows())
        {
            if(!GetFileInformationByHandle(file.SafeFileHandle,out var info))throw new IOException("Could not verify file identity. No change was applied.");
            if(info.NumberOfLinks!=1)throw new IOException("Hard-linked files cannot be edited through this action. No change was applied.");
        }
        CheckLinks(Path.GetDirectoryName(plan.BackupPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(plan.BackupPath)!);CheckLinks(Path.GetDirectoryName(plan.BackupPath)!);
        using var backup=new FileStream(plan.BackupPath,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);
        backup.Write(current);backup.Flush(true);backup.Position=0;
        var verified=new byte[current.Length];backup.ReadExactly(verified);
        if(!verified.SequenceEqual(current))throw new IOException("Backup verification failed. No change was applied.");
        token.ThrowIfCancellationRequested();
        try
        {
            file.Position=0;writeCandidate(file,plan.After);file.SetLength(plan.After.Length);file.Flush(true);
            file.Position=0;var result=new byte[plan.After.Length];file.ReadExactly(result);
            if(!result.SequenceEqual(plan.After))throw new IOException("File verification failed.");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            try{file.Position=0;file.Write(current);file.SetLength(current.Length);file.Flush(true);}
            catch(Exception restore) when(restore is IOException or UnauthorizedAccessException)
            {throw new IOException("The write and automatic restore failed. Restore the original file from backup: "+plan.BackupPath,restore);}
            throw new IOException("The write failed; original contents were restored. Backup: "+plan.BackupPath,ex);
        }
    }
    /// <summary>Credential config files stay out of model excerpts. Their fingerprint is still the file on disk, read only for this local edit.</summary>
    private static string Fingerprint(string root, string relative, int? line)
    {
        try { return FindingCodeExcerpt.ReadSnapshot(root, relative, line).Fingerprint; }
        catch (IOException ex) when (ex.Message.Contains("cannot be attached as code.", StringComparison.Ordinal))
        {
            return ConfigSecretValues.TryRead(root, relative)?.Fingerprint
                ?? throw new IOException(ex.Message, ex);
        }
    }

    private static void CheckLinks(string path)
    {
        for(string? part=path;part!=null;part=Path.GetDirectoryName(part))
            if((File.Exists(part) || Directory.Exists(part)) && (File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Linked source or backup paths are not supported.");
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct FileInfoData
    {
        public uint Attributes;public System.Runtime.InteropServices.ComTypes.FILETIME Created,Accessed,Written;
        public uint Volume,SizeHigh,SizeLow,NumberOfLinks,IndexHigh,IndexLow;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle,out FileInfoData info);
}
