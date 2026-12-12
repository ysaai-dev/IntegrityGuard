using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Controls;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.Views;
public sealed class AiValidationResultsDialog:Window
{
    public bool SetupRequested {get;private set;}
    public bool DetectedChecksRequested {get;private set;}

    public AiValidationResultsDialog(AiCodeProposalReview review,string diagnostics="",bool canSetupValidation=false,string? detectedChecks=null)
    {
        Title="Validation results";Width=850;Height=640;MinWidth=560;MinHeight=400;MaxHeight=SystemParameters.WorkArea.Height*0.9;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var layout=new DockPanel{Margin=new Thickness(20)};
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        if(detectedChecks!=null)
        {
            var detected=new IconTextButton{Label="Use detected checks…",IsAccent=true,IsCompact=true,Margin=new Thickness(0,0,8,0),ToolTip=detectedChecks+"\nReview and confirm commands in the next step. Nothing runs from this dialog."};
            detected.Click+=(_,_)=>{DetectedChecksRequested=true;Close();};actions.Children.Add(detected);
        }
        if(canSetupValidation)
        {
            var setup=new IconTextButton{Label="Choose checks…",IsSecondary=true,IsCompact=true,IconSvgSource="pack://application:,,,/Assets/09_settings.svg",Margin=new Thickness(0,0,8,0),ToolTip="Open validation setup for this proposal. No checks or model requests run during setup."};
            setup.Click+=(_,_)=>{SetupRequested=true;Close();};
            actions.Children.Add(setup);
        }
        var close=new IconTextButton{Label="Close",IsSecondary=true,IsCompact=true,IsCancel=true};close.Click+=(_,_)=>Close();actions.Children.Add(close);
        DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
        var items=new StackPanel();
        if(detectedChecks!=null)items.Children.Add(Text("Available project checks (not run):\n"+detectedChecks,13));
        items.Children.Add(Text(AiValidationPresentation.Outcome(review.ValidationChecks),19,true));items.Children.Add(Text(AiValidationPresentation.NextStep(review.ValidationChecks),13));
        foreach(var row in AiValidationPresentation.Rows(review.ValidationChecks))
        {
            var content=new StackPanel();content.Children.Add(Text(row.Name+" — "+row.Status,14,true));content.Children.Add(Text(row.Detail,12));content.Children.Add(Text("Next: "+row.NextAction,12));
            items.Children.Add(new Border{Child=content,BorderBrush=Brushes.LightGray,BorderThickness=new Thickness(1),Padding=new Thickness(12),Margin=new Thickness(0,8,0,0),CornerRadius=new CornerRadius(6)});
        }
        if(!string.IsNullOrWhiteSpace(diagnostics))items.Children.Add(new Expander{Header="Command output (untrusted diagnostic text)",Content=new TextBox{Text=diagnostics,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily("Consolas"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=240},Margin=new Thickness(0,12,0,0)});
        layout.Children.Add(new ScrollViewer{Content=items,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Content=layout;
    }
    private static TextBlock Text(string value,int size,bool bold=false)=>new(){Text=value,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)};
}
