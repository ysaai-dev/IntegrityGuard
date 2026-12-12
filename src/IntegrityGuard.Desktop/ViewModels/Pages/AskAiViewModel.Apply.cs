using System.IO;
using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Infrastructure.Services;
namespace IntegrityGuard.Desktop.ViewModels.Pages;
public sealed partial class AskAiViewModel
{
    private async Task ApplyReviewedProposalAsync()
    {
        var review=CodeReview;
        if(proposalApplier==null || review==null || _snapshotRoot==null || _snapshotPath==null || _snapshotFingerprint==null
            || _reviewedCode!=review.ProposedCode || _reviewedOriginal!=review.OriginalExcerpt || !await CheckContextFreshnessAsync())return;
        var version=_contextVersion;var root=_snapshotRoot;var path=_snapshotPath;var fingerprint=_snapshotFingerprint;var line=_snapshotLine;
        IsBusy=true;Status="Preparing the reviewed change and backup plan…";
        try
        {
            var plan=await Task.Run(()=>proposalApplier.Prepare(root,path,line,fingerprint,review));
            if(version!=_contextVersion || !ReferenceEquals(review,CodeReview))return;
            var owner=System.Windows.Application.Current.Windows.OfType<AskAiWindow>().FirstOrDefault(w=>w.IsActive);
            var message=$"Apply the reviewed replacement to:\n{Path.Combine(root,path)}\n\nBackup before writing:\n{plan.BackupPath}\n\n{AiValidationPresentation.Outcome(review.ValidationChecks)}\n\nAI-generated code can change application behavior. Optional checks are not required, and a complete response is not proof of a safe fix. The entire file must still match the attached snapshot.\n\nApply this exact change now?";
            if(AppMessageBox.Show(message,"Apply proposed fix",MessageBoxButton.YesNo,MessageBoxImage.Warning,owner)!=MessageBoxResult.Yes){Status="Apply cancelled. No file was changed.";return;}
            if(version!=_contextVersion || !ReferenceEquals(review,CodeReview))return;
            var applied=await proposalApplier.ApplyAsync(plan);
            CodeReview=null;ProposalRevisionQuestion=null;Sources.Clear();PerformanceSummary="";ExecutionModeLabel="Applied locally · no model request";_conversation.Clear();OnPropertyChanged(nameof(ConversationLabel));
            try
            {
                var snapshot=await Task.Run(()=>FindingCodeExcerpt.ReadSnapshot(root,path,_snapshotLine));
                foreach(var old in ContextChoices.Where(c=>c.Name=="Code excerpt").ToArray())ContextChoices.Remove(old);
                ContextChoices.Add(new AiContextChoice("Code excerpt",snapshot.Excerpt,true,UpdateIncludedContext));
                FindingContext=AiFindingContext.Create(ContextChoices.Where(c=>c.Include).Select(c=>new AiFindingField(c.Name,c.Value)));
                _snapshotFingerprint=snapshot.Fingerprint;_attachedCodeNeedsRefresh=false;
                ContextFreshnessMessage=snapshot.Fingerprint==applied.Fingerprint?"Applied code is included. Scanner verification is pending.":"The file changed again after applying. Rescan current files and review the additional edit.";
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException)
            { _attachedCodeNeedsRefresh=true;ContextFreshnessMessage="The proposal was applied, but attached code could not be refreshed. Review current files before another repair."; }
            _appliedProposal=applied;_liveRescanStatus=null;UseAdvancedValidation=false;
            Answer=$"Reviewed proposal applied to {path}.\n\nBackup: {applied.BackupPath}\n\n{AiValidationPresentation.Outcome(review.ValidationChecks)}\n\nRescan the finding next. Applying did not run tests, scanners, or create a baseline.";
            Status="Applied with backup · rescan pending";NotifyRepairWorkflow();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or InvalidDataException)
        {Status="Apply stopped: "+ex.Message;AppMessageBox.Show(Status,"Apply proposed fix",icon:MessageBoxImage.Warning);}
        finally{IsBusy=false;NotifyRepairWorkflow();}
    }
    private async Task RescanAppliedFindingAsync()
    {
        if(_appliedProposal==null || _repairFindingId is not Guid id || findingVerification==null || !CanEditContext)return;
        var scanner=FindingContext?.Fields.FirstOrDefault(f=>f.Name=="Scanner")?.Value??"Reporting scanner";
        var rule=FindingContext?.Fields.FirstOrDefault(f=>f.Name=="Rule")?.Value??"Selected rule";
        var path=_snapshotPath??"Selected file";var version=_contextVersion;
        var receipt=_appliedProposal;
        var window=new SecurityScanProgressWindow(path,[scanner],"Check current files using the existing Verify fix action. This does not run functional or attack tests."){Title="Rescan applied fix"};
        DialogOwnerHelper.ApplyOwner(window,System.Windows.Application.Current.Windows.OfType<AskAiWindow>().FirstOrDefault(w=>w.IsActive));
        IsBusy=true;Status="Rescanning current files with "+scanner+"…";window.Show();
        try
        {
            var result=await findingVerification.VerifyAsync(id,window.Progress,window.CancellationToken);
            if(version!=_contextVersion)return;
            window.ShowVerificationOutcome(result,scanner,rule,path);
            var summary=result=="Not detected in successful rescan"
                ?"The scanner no longer detects this finding. No functional or attack tests ran as part of this rescan."
                :scanner+": "+result+". No fix is confirmed by this result.";
            foreach(var old in ContextChoices.Where(c=>c.Name=="Last verification").ToArray())ContextChoices.Remove(old);
            ContextChoices.Add(new AiContextChoice("Last verification",result,true,UpdateIncludedContext));
            FindingContext=AiFindingContext.Create(ContextChoices.Where(c=>c.Include).Select(c=>new AiFindingField(c.Name,c.Value)));
            _appliedProposal=receipt;_liveRescanStatus=summary;_adviceScannerRecheckPassed=result=="Not detected in successful rescan";Status=summary;ExecutionModeLabel="Scanner verification · no model request";
            ContextFreshnessMessage="The attached code is from the applied change. Latest rescan: "+result+".";
            Answer=$"Reviewed proposal applied to {path}.\n\nBackup: {receipt.BackupPath}\n\n{summary}\n\nThis result covers the selected scanner finding, not overall security or application behavior. No baseline was created.";
            NotifyRepairWorkflow();
            if(_refreshFindingList!=null)
            {
                try{await _refreshFindingList();}
                catch{Status=summary+" Refresh Vulnerabilities to reload the list.";}
            }
            await window.WaitUntilClosedAsync();
        }
        catch(Exception)
        {
            _appliedProposal=receipt;_adviceScannerRecheckPassed=false;_liveRescanStatus="Rescan did not complete; no fix is confirmed.";
            Status=_liveRescanStatus;Answer="The proposal was applied with backup: "+receipt.BackupPath+"\n\n"+_liveRescanStatus;NotifyRepairWorkflow();window.ShowVerificationOutcome("Verification failed - not confirmed",scanner,rule,path);
            await window.WaitUntilClosedAsync();
        }
        finally{if(window.IsVisible)window.Close();IsBusy=false;NotifyRepairWorkflow();}
    }
}
