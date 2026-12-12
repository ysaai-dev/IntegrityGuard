using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Desktop.Services;
using System.Windows;

namespace IntegrityGuard.Desktop.ViewModels.Pages;
public sealed partial class AskAiViewModel
{
    private string? _snapshotRoot,_snapshotPath,_snapshotFingerprint;
    private int? _snapshotLine;
    private bool _reviewingUpdatedContext;
    private bool _attachedCodeNeedsRefresh;
    [ObservableProperty] private string _contextFreshnessMessage="";
    public bool HasRefreshableContext=>_snapshotRoot!=null && _snapshotPath!=null && !_scanContext;
    private bool CanRefreshCodeContext()=>CanEditContext && HasRefreshableContext;
    public async Task<bool> CheckContextFreshnessAsync()
    {
        if(_reviewingUpdatedContext || !CanEditContext || !HasRefreshableContext || _snapshotFingerprint==null || !ContextChoices.Any(c=>c.Name=="Code excerpt" && c.Include))return true;
        var version=_contextVersion;var root=_snapshotRoot!;var path=_snapshotPath!;var fingerprint=_snapshotFingerprint;
        IsContextLoading=true;
        try
        {
            var current=await Task.Run(()=>FindingCodeExcerpt.ReadSnapshot(root,path,_snapshotLine));
            if(version!=_contextVersion)return false;
            var same=current.Fingerprint==fingerprint;
            _attachedCodeNeedsRefresh=!same;NotifyRepairWorkflow();
            ContextFreshnessMessage=same?"Attached code matches the file at the last check.":"The file changed after attachment. Choose Update attached code before requesting another repair.";
            if(!same)Status=ContextFreshnessMessage;
            return same;
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {if(version==_contextVersion){_attachedCodeNeedsRefresh=true;NotifyRepairWorkflow();ContextFreshnessMessage="The attached file could not be rechecked. Update attached code or remove code context before requesting a repair.";Status=ContextFreshnessMessage;}return false;}
        finally{if(version==_contextVersion)IsContextLoading=false;}
    }
    [RelayCommand(CanExecute=nameof(CanRefreshCodeContext))]
    private async Task RefreshCodeContextAsync()
    {
        var version=_contextVersion;FindingCodeExcerpt.Snapshot snapshot;
        var root=_snapshotRoot!;var path=_snapshotPath!;var line=_snapshotLine;
        IsContextLoading=true;
        try{snapshot=await Task.Run(()=>FindingCodeExcerpt.ReadSnapshot(root,path,line));}
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {if(version==_contextVersion){Status="Current code could not be loaded: "+ex.Message;IsContextLoading=false;}return;}
        if(version!=_contextVersion)return;
        IsContextLoading=false;
        var dialog=new AiUpdatedCodeDialog(snapshot.Excerpt);
        DialogOwnerHelper.ApplyOwner(dialog,System.Windows.Application.Current.Windows.OfType<AskAiWindow>().FirstOrDefault(w=>w.IsActive));
        bool included;
        _reviewingUpdatedContext=true;
        try{included=dialog.ShowDialog()==true;}finally{_reviewingUpdatedContext=false;}
        if(!included || version!=_contextVersion)return;
        var previous=ContextChoices.FirstOrDefault(c=>c.Name=="Code excerpt");
        if(previous!=null)ContextChoices.Remove(previous);
        ContextChoices.Add(new AiContextChoice("Code excerpt",snapshot.Excerpt,true,UpdateIncludedContext));
        _snapshotFingerprint=snapshot.Fingerprint;
        UpdateIncludedContext();_attachedCodeNeedsRefresh=false;NotifyRepairWorkflow();ContextFreshnessMessage="Updated code included. Previous proposal cleared; press Ask when ready.";
    }
}
