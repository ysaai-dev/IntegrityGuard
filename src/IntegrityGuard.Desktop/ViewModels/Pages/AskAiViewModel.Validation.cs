using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class AskAiViewModel
{
    private string? _guidedValidationProfilePath;
    private AiValidationProfile? _detectedValidationProfile;
    private AiCodeProposalReview? _diagnosticReview;
    private string _validationDiagnostics="";
    public string ValidationWorkflowHint => _detectedValidationProfile!=null?"Detected checks selected. Review and confirm their commands with Check proposed fix; nothing has run.":_guidedValidationProfilePath != null && System.IO.File.Exists(_guidedValidationProfilePath)
        ? "Checks saved. Next: Test proposed fix… to review commands and run them on temporary copies."
        : "Start with Choose checks… so IntegrityGuard knows how to test this fix. Then review commands, test the fix, and review the results.";
    [RelayCommand(CanExecute=nameof(CanReviewCodeFix))]
    private void ReviewValidationResults()
    {
        if(CodeReview==null)return;
        AiValidationProfile? detected=null;
        if(_guidedValidationProfilePath==null && _detectedValidationProfile==null && _snapshotRoot!=null && _snapshotPath!=null)
        {
            try
            {
                var commands=AiValidationSetup.Discover(_snapshotRoot,_snapshotPath).Suggestions
                    .Where(s=>AiValidationSetup.IsToolFileAvailable(s.Executable)).Select(s=>new AiValidationCommand(s.Kind,s.Executable!,s.Arguments)).ToArray();
                if(commands.Length>0)detected=AiValidationSetup.Create(_snapshotRoot,_snapshotPath,commands) with {CompareFunctionalBaseline=commands.Any(c=>c.Kind==AiCodeCheckKind.ProjectTests)};
            }
            catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException){ /* Unavailable checks remain Not run. */ }
        }
        var description=detected==null?null:string.Join("\n",detected.Commands.Select(c=>c.Kind+": "+c.Executable+" "+string.Join(" ",c.Arguments)));
        var dialog=new IntegrityGuard.Desktop.Views.AiValidationResultsDialog(CodeReview,ReferenceEquals(_diagnosticReview,CodeReview)?_validationDiagnostics:"",canSetupValidation:CanEditContext,detectedChecks:description);
        IntegrityGuard.Desktop.Services.DialogOwnerHelper.ApplyOwner(dialog,System.Windows.Application.Current.Windows.OfType<IntegrityGuard.Desktop.Views.AskAiWindow>().FirstOrDefault(w=>w.IsActive));
        dialog.ShowDialog();
        _reviewedResults=CodeReview;NotifyRepairWorkflow();
        if(dialog.DetectedChecksRequested && detected!=null)
        {
            _detectedValidationProfile=detected;_reviewedResults=null;_diagnosticReview=null;_validationDiagnostics="";
            OnPropertyChanged(nameof(ValidationWorkflowHint));
            var checks=AiValidationSetup.ResetSuccessfulChecks(CodeReview.ValidationChecks);
            CodeReview=CodeReview with {ValidationChecks=checks,ValidationSummary=string.Join(" · ",checks.Select(c=>c.Name+": "+c.StatusText))};
            NotifyRepairWorkflow();
            Status="Detected checks selected. Choose Check proposed fix to review and confirm commands; nothing has run.";
        }
        if(dialog.SetupRequested)SetupValidation();
    }
    [RelayCommand]
    private void SetupValidation()
    {
        if(!CanEditContext)return;
        var dialog=new IntegrityGuard.Desktop.Views.AiValidationSetupDialog(projectFolder:_snapshotRoot,sourceFile:_snapshotPath,proposal:CodeReview,scanner:FindingContext?.Fields.FirstOrDefault(f=>f.Name=="Scanner")?.Value,rescanPlan:configuredRescans==null?null:()=>ConfiguredRescanPlan());
        IntegrityGuard.Desktop.Services.DialogOwnerHelper.ApplyOwner(dialog,System.Windows.Application.Current.Windows.OfType<IntegrityGuard.Desktop.Views.AskAiWindow>().FirstOrDefault(w=>w.IsActive));
        if(dialog.ShowDialog()==true)
        {
            _guidedValidationProfilePath=dialog.SavedProfilePath;
            _detectedValidationProfile=null;
            OnPropertyChanged(nameof(ValidationWorkflowHint));NotifyRepairWorkflow();
            if(CodeReview is { } previous)
            {
                var checks=AiValidationSetup.ResetSuccessfulChecks(previous.ValidationChecks);
                CodeReview=previous with {ValidationChecks=checks,ValidationSummary=string.Join(" · ",checks.Select(c=>c.Name+": "+c.StatusText))};
            }
            Status="Validation setup saved. Select Test proposed fix… to review and run its commands. Nothing ran while setting up.";
        }
    }
    private AiConfiguredRescanPlan ConfiguredRescanPlan()
    {
        if(_snapshotRoot==null || _snapshotPath==null)return new(false,"Use Ask yAI from a selected local finding with its current code to prepare a configured rescan.");
        return configuredRescans?.Describe(FindingContext?.Fields.FirstOrDefault(f=>f.Name=="Scanner")?.Value,
            FindingContext?.Fields.FirstOrDefault(f=>f.Name=="Rule")?.Value)
            ??new(false,"Configured scanner reuse is unavailable in this session.");
    }
    [ObservableProperty] private bool _isValidating;
    private bool CanValidateProject() => !IsBusy && !IsContextLoading && CodeReview is {NeedsCompletion:false}
        && !CodeReview.ValidationChecks.Any(c=>c.Kind==AiCodeCheckKind.SourceIntegrity && c.Status==AiCodeCheckStatus.Failed);

    [RelayCommand(CanExecute=nameof(CanValidateProject),IncludeCancelCommand=true)]
    private async Task ValidateProjectAsync(CancellationToken cancellationToken)
    {
        var review=CodeReview;
        if(review==null || !await CheckContextFreshnessAsync())return;
        var profilePath=_guidedValidationProfilePath;
        if(_detectedValidationProfile==null && (profilePath==null || !System.IO.File.Exists(profilePath)))
        {
            SetupValidation();
            profilePath=_guidedValidationProfilePath;
            if(profilePath==null || !System.IO.File.Exists(profilePath))return;
            review=CodeReview;
            if(review==null)return;
        }
        try
        {
            var profile=_detectedValidationProfile??AiProjectValidation.Load(profilePath!);
            if(_snapshotRoot!=null && _snapshotPath!=null && !System.IO.Path.GetFullPath(System.IO.Path.Combine(profile.ProjectRoot,profile.RelativePath)).Equals(System.IO.Path.GetFullPath(System.IO.Path.Combine(_snapshotRoot,_snapshotPath)),StringComparison.OrdinalIgnoreCase))
                throw new System.IO.InvalidDataException("The saved checks target a different file. Choose checks for this finding before running them.");
            AiRescanTarget? rescanTarget=null;
            if(profile.UseConfiguredRescan)
            {
                if(configuredRescans==null || !ConfiguredRescanPlan().Available)throw new System.IO.InvalidDataException("Configured rescan is unavailable. Reopen Choose checks and review scanner settings.");
                if(_snapshotRoot==null || _snapshotPath==null || !System.IO.Path.GetFullPath(System.IO.Path.Combine(profile.ProjectRoot,profile.RelativePath)).Equals(System.IO.Path.GetFullPath(System.IO.Path.Combine(_snapshotRoot,_snapshotPath)),StringComparison.OrdinalIgnoreCase))
                    throw new System.IO.InvalidDataException("The validation target must be the approved finding file for configured rescanning.");
                rescanTarget=new("Semgrep",FindingContext!.Fields.First(f=>f.Name=="Rule").Value,profile.RelativePath);
            }
            var commands=string.Join("\n",profile.Commands.Select(c=>$"{c.Kind}: {c.Executable} {string.Join(" ",c.Arguments)} ({c.TimeoutSeconds}s limit)"));
            if(MessageBox.Show($"Project: {profile.ProjectRoot}\nTarget: {profile.RelativePath}\n\n{commands}\n{(profile.UseConfiguredRescan?"Configured Semgrep: scan original and proposed copies with current Security settings; the selected rule/file must reproduce on the original. May access the network.\n":"")}\n{(profile.CompareFunctionalBaseline?"Functional tests run twice: original and candidate must both pass.\n":"")}Attack tests, when selected, run against original and candidate copies.\n\nRun these project commands in temporary copies? Commands run as your Windows user and can access other files or the network. This is not a security sandbox. The application patches only the temporary source. Total limit: five minutes. No model calls run.","Review validation commands",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            var version=_contextVersion;
            CodeReview=review with {ValidationChecks=review.ValidationChecks.Select(c=>c.Kind is AiCodeCheckKind.ProjectTests or AiCodeCheckKind.AttackRegression or AiCodeCheckKind.TargetedRescan
                ?c with {Status=AiCodeCheckStatus.NotRun,Detail="New validation attempt pending."}:c).ToArray()};
            IsBusy=true;IsValidating=true;Status="Validating a temporary project copy…";
            var nativeProgress=new Progress<string>(message=>{if(version==_contextVersion && IsValidating)Status=message;});
            var result=await Task.Run(()=>AiProjectValidation.RunAsync(profile,review,cancellationToken,rescanTarget==null?null:(before,after,ct)=>configuredRescans!.RunAsync(rescanTarget,before,after,ct,nativeProgress)),cancellationToken);
            if(version!=_contextVersion)return;
            CodeReview=review with {ValidationChecks=result.Checks,ValidationSummary=string.Join(" · ",result.Checks.Select(c=>c.Name+": "+c.StatusText))};
            ProposalRevisionQuestion=result.Checks.Any(c=>c.Status==AiCodeCheckStatus.Failed)?result.RevisionQuestion:null;
            _diagnosticReview=CodeReview;_validationDiagnostics=result.Diagnostics;
            Answer+="\n\nProject validation results (temporary copies; not applied):\n"+AiValidationPresentation.Outcome(result.Checks)+"\n"+AiValidationPresentation.NextStep(result.Checks)+"\nChoose Review validation results for individual checks and command output.";
            Status=AiValidationPresentation.Outcome(result.Checks);
        }
        catch(OperationCanceledException){Status="Validation cancelled or timed out; incomplete checks are not passes.";}
        catch(Exception error) when(error is System.IO.IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {Status="Validation stopped: "+error.Message;}
        finally{IsValidating=false;IsBusy=false;}
    }

    [RelayCommand]
    private void AddRepairContext()
    {
        if(!CanEditContext || FindingContext==null || FindingContext.IsScan)return;
        var fields=ContextChoices.Select(c=>new AiFindingField(c.Name,c.Value)).ToArray();
        var dialog=new IntegrityGuard.Desktop.Views.AiRepairContextDialog(fields,AiRepairGuidance.NeedsBehaviorContract(fields));
        IntegrityGuard.Desktop.Services.DialogOwnerHelper.ApplyOwner(dialog,
            System.Windows.Application.Current.Windows.OfType<IntegrityGuard.Desktop.Views.AskAiWindow>().FirstOrDefault(x=>x.IsActive));
        if(dialog.ShowDialog()!=true)return;
        foreach(var item in dialog.Details)
        {
            var existing=ContextChoices.FirstOrDefault(c=>c.Name==item.Name);if(existing!=null)ContextChoices.Remove(existing);
            if(!string.IsNullOrWhiteSpace(item.Value))ContextChoices.Add(new AiContextChoice(item.Name,item.Value,true,UpdateIncludedContext));
        }
        UpdateIncludedContext();
        _repairNeedsContext=AiRepairGuidance.NeedsBehaviorContract(ContextChoices.Select(c=>new AiFindingField(c.Name,c.Value)));
        NotifyRepairWorkflow();
    }
}
