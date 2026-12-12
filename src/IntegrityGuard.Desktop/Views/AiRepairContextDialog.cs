using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Controls;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.Views;

public sealed class AiRepairContextDialog:Window
{
    private readonly List<(string Name,TextBox Input)> inputs=[];
    public IReadOnlyList<AiFindingField> Details => inputs.Select(item=>new AiFindingField(item.Name,item.Input.Text)).ToArray();
    public AiRepairContextDialog(IEnumerable<AiFindingField> current, bool prioritizeBehaviorContract = false)
    {
        var currentFields=current.ToArray();
        Title=prioritizeBehaviorContract?"Add Behavior to preserve contract":"Add repair context (optional)";Width=690;Height=670;MinWidth=480;MinHeight=430;
        MaxHeight=SystemParameters.WorkArea.Height*0.9;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var grid=new Grid{Margin=new Thickness(20)};
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var header=new StackPanel();
        var heading=new DockPanel();
        var info=new Button{Width=28,Height=28,Padding=new Thickness(0),Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Top,
            Content=new SharpVectors.Converters.SvgViewbox{Source=new Uri("pack://application:,,,/IntegrityGuard;component/Assets/information.svg"),Width=20,Height=20}};
        if(TryFindResource("InformationIconButton") is Style style)info.Style=style;
        System.Windows.Automation.AutomationProperties.SetName(info,"About optional repair context");
        var tip=new ToolTip{Content=new TextBlock{Text="Use extra context when the finding excerpt is missing relevant information. Every field is optional. Add only details you know; leave others blank. Exclude passwords, keys, connection secrets and unrelated code. Including details clears the previous answer and conversation. Nothing is sent until you press Ask, and no files are changed.",TextWrapping=TextWrapping.Wrap,MaxWidth=410},PlacementTarget=info,StaysOpen=false};
        info.ToolTip=tip;info.Click+=(_,_)=>tip.IsOpen=!tip.IsOpen;
        DockPanel.SetDock(info,Dock.Right);heading.Children.Add(info);
        heading.Children.Add(new TextBlock{Text=prioritizeBehaviorContract?"Behavior contract needed before Propose":"Optional details for a better fix",FontSize=20,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        header.Children.Add(heading);
        header.Children.Add(new TextBlock{Text=prioritizeBehaviorContract
            ?"Paste a bounded JSON contract in Behavior to preserve, then Include these details and Propose again. IntegrityGuard will not guess allowed keys."
            :"Use this when the code excerpt is missing relevant information. Fill in only what you know; you can leave any field blank.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12),Foreground=Brushes.DimGray});grid.Children.Add(header);
        var fields=new StackPanel();
        var guidance=new Expander {Header="What context would help?", IsExpanded=prioritizeBehaviorContract, Margin=new Thickness(0,0,0,14),
            Content=new TextBlock {Text=string.Join("\n\n",AiRepairGuidance.ContextChecklist(currentFields)),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,8,0,0)}};
        fields.Children.Add(guidance);
        var descriptions=new[]{
            ("Scanner match",1200,"Paste the exact scanner warning and matched code, if available.","Example: SQL injection at line 42: connection.execute(query)"),
            ("Related code",3000,"Add relevant surrounding functions or callers missing from the excerpt.","Example: the function that builds query or validates its input."),
            ("Behavior to preserve",1200,prioritizeBehaviorContract
                ?"Required for this finding: paste the allowed-keys JSON contract for the preferences merge."
                :"Describe what users must still be able to do after the repair. For a preferences merge, paste the allowed-keys JSON contract here.",
                "Example: {\"additionalProperties\":false,\"partialUpdates\":true,\"properties\":{\"mode\":{\"enum\":[\"compact\",\"wide\"]},\"limit\":{\"type\":\"integer\",\"minimum\":1,\"maximum\":100}}}"),
            ("Project details",1200,"Describe runtime/framework versions, dependencies or behavior the fix must preserve.","Example: Python 3.12, SQLite; keep the existing login responses.")};
        if(prioritizeBehaviorContract)
            descriptions=[descriptions[2],descriptions[0],descriptions[1],descriptions[3]];
        TextBox? behaviorInput=null;
        foreach(var item in descriptions)
        {
            fields.Children.Add(new TextBlock{Text=item.Item1+(prioritizeBehaviorContract && item.Item1=="Behavior to preserve"?" (needed)":" (optional)"),FontWeight=FontWeights.SemiBold});
            fields.Children.Add(new TextBlock{Text=item.Item3,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,2)});
            fields.Children.Add(new TextBlock{Text=item.Item4,TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,FontSize=12,Margin=new Thickness(0,0,0,5)});
            var input=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=82,MaxLength=item.Item2,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                Text=currentFields.FirstOrDefault(f=>f.Name==item.Item1)?.Value??"",Margin=new Thickness(0,0,0,14)};
            System.Windows.Automation.AutomationProperties.SetName(input,item.Item1+(prioritizeBehaviorContract && item.Item1=="Behavior to preserve"?" (needed)":" (optional)"));
            if(item.Item1=="Behavior to preserve")behaviorInput=input;
            inputs.Add((item.Item1,input));fields.Children.Add(input);
        }
        if(behaviorInput!=null)Loaded+=(_,_)=>behaviorInput.Focus();
        var scroll=new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetRow(scroll,1);grid.Children.Add(scroll);
        var footer=new StackPanel{Margin=new Thickness(0,12,0,0)};
        footer.Children.Add(new TextBlock{Text="Including details clears the previous answer and conversation. Nothing is sent until you press Ask. No files are changed. Do not include secrets.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,FontSize=12,Margin=new Thickness(0,0,0,10)});
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=new IconTextButton{Label="Cancel",IsSecondary=true,IsCancel=true,IconSvgSource="pack://application:,,,/IntegrityGuard;component/Assets/cancel_dialog.svg",Margin=new Thickness(0,0,8,0)};
        // IsCancel delegates Cancel and Escape to IconTextButton; do not close twice.
        var include=new IconTextButton{Label="Include these details",IsAccent=true,IconSvgSource="pack://application:,,,/IntegrityGuard;component/Assets/add_white.svg",HorizontalAlignment=HorizontalAlignment.Right};
        include.Click+=(_,_)=>DialogResult=true;
        actions.Children.Add(cancel);actions.Children.Add(include);footer.Children.Add(actions);Grid.SetRow(footer,2);grid.Children.Add(footer);Content=grid;
    }
}
