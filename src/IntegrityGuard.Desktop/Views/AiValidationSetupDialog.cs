using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Desktop.Controls;

namespace IntegrityGuard.Desktop.Views;

public sealed class AiValidationSetupDialog:Window
{
    private sealed class Check
    {
        public CheckBox Include {get;}=new();
        public TextBox Executable {get;}=new();
        public TextBox Arguments {get;}=new(){AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=105,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        public TextBox Timeout {get;}=new(){Text="60",Width=80,MaxLength=3};
        public TextBlock Hint {get;}=Text("");
        public TextBlock Status {get;}=Text("Not run · not selected",12);
        public StackPanel Panel {get;}=new();
        public TextBlock Availability {get;}=Text("Choose a project first.",14,true);
        public TextBlock ToolInstructions {get;}=Text("");
        public StackPanel ToolLinks {get;}=new(){Orientation=Orientation.Horizontal};
        public Expander Advanced {get;}=new(){Header="Advanced: custom tool and command",Margin=new Thickness(0,14,0,0)};
        public bool CustomEdited;
        public bool NativeReady;
        public AiSuggestedValidation? Suggestion;
    }
    private static readonly Brush Muted=new SolidColorBrush(Color.FromRgb(100,116,139));
    private static readonly Brush Line=new SolidColorBrush(Color.FromRgb(226,232,240));
    private readonly TextBox folder=new(){IsReadOnly=true},target=new(){IsReadOnly=true};
    private readonly TextBlock findings=Text("Choose a project folder and the source file affected by the finding.");
    private readonly Dictionary<AiCodeCheckKind,Check> checks=[];
    private readonly ListBox checkList=new(){BorderThickness=new Thickness(0),Background=Brushes.Transparent};
    private readonly ContentControl editor=new();
    private readonly ContentControl body=new();
    private readonly StackPanel projectPage=new(),reviewPage=new();
    private readonly ScrollViewer reviewScroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    private readonly Grid checksPage=new();
    private readonly List<TextBlock> steps=[];
    private readonly TextBlock subtitle=Text("");
    private readonly TextBlock error=Text("",12);
    private readonly IconTextButton back=Button("Back",false,null),next=Button("Continue",true,"next_change.svg");
    private readonly CheckBox compareFunctionalBaseline=new(){Content="Also run functional tests on the original copy to check preserved behavior",IsChecked=false,Margin=new Thickness(0,12,0,0)};
    private int step;
    private bool updatingSuggestions;
    private readonly string? reportingScanner;
    private readonly Func<AiConfiguredRescanPlan>? configuredRescanPlan;
    public string? SavedProfilePath {get;private set;}

    public AiValidationSetupDialog(string? projectFolder=null,string? sourceFile=null,AiCodeProposalReview? proposal=null,string? scanner=null,Func<AiConfiguredRescanPlan>? rescanPlan=null)
    {
        reportingScanner=scanner;configuredRescanPlan=rescanPlan;
        Title="Choose checks for this fix";Width=940;Height=690;MinWidth=760;MinHeight=520;
        MaxHeight=SystemParameters.WorkArea.Height*0.92;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=new SolidColorBrush(Color.FromRgb(248,250,252));
        var layout=new Grid{Margin=new Thickness(24)};
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Content=layout;
        var header=new DockPanel();
        var info=new System.Windows.Controls.Button{Width=28,Height=28,Padding=new Thickness(0),VerticalAlignment=VerticalAlignment.Top,
            Content=new SharpVectors.Converters.SvgViewbox{Source=new Uri(Asset("information.svg")),Width=20,Height=20}};
        if(TryFindResource("InformationIconButton") is Style infoStyle)info.Style=infoStyle;
        var help=new ToolTip{PlacementTarget=info,StaysOpen=false,Content=new TextBlock{MaxWidth=380,TextWrapping=TextWrapping.Wrap,
            Text="Setup reads project file names and searches for installed tools. It never runs commands. Suggestions are optional; custom tools work for any language. Saving a profile does not validate a fix. When you run validation later, commands execute as your Windows user in temporary project copies, not an OS sandbox."}};
        info.ToolTip=help;info.Click+=(_,_)=>help.IsOpen=!help.IsOpen;
        System.Windows.Automation.AutomationProperties.SetName(info,"About project validation setup");DockPanel.SetDock(info,Dock.Right);header.Children.Add(info);
        var heading=new StackPanel();heading.Children.Add(Text("Choose checks…",24,true));heading.Children.Add(subtitle);header.Children.Add(heading);layout.Children.Add(header);
        var progress=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,20,0,18)};
        foreach(var label in new[]{"1  Project","2  Checks","3  Review"}){var text=Text(label,13,true);text.Margin=new Thickness(0,0,34,0);steps.Add(text);progress.Children.Add(text);}
        Grid.SetRow(progress,1);layout.Children.Add(progress);Grid.SetRow(body,2);layout.Children.Add(body);
        BuildProject();BuildChecks();reviewScroll.Content=reviewPage;
        var plan=new Expander {Header="What should the checks prove?",Margin=new Thickness(0,14,0,0),
            Content=Text(string.Join("\n\n",AiRepairGuidance.TestPlan(proposal?.OriginalExcerpt??"")))};
        projectPage.Children.Add(plan);
        projectPage.Children.Add(compareFunctionalBaseline);
        var footer=new Grid{Margin=new Thickness(0,16,0,0)};footer.ColumnDefinitions.Add(new ColumnDefinition());footer.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        error.Foreground=new SolidColorBrush(Color.FromRgb(185,28,28));error.Margin=new Thickness(0,0,16,0);footer.Children.Add(error);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=Button("Cancel",false,"cancel_dialog.svg");cancel.IsCancel=true;
        back.Icon="←";back.Click+=(_,_)=>ShowStep(step-1);next.Click+=(_,_)=>Advance();
        actions.Children.Add(cancel);actions.Children.Add(back);actions.Children.Add(next);Grid.SetColumn(actions,1);footer.Children.Add(actions);Grid.SetRow(footer,3);layout.Children.Add(footer);
        ShowStep(0);
        if(projectFolder!=null && sourceFile!=null){folder.Text=projectFolder;target.Text=sourceFile;Detect();}
    }
    private static string Asset(string name)=>"pack://application:,,,/IntegrityGuard;component/Assets/"+name;
    private static IconTextButton Button(string label,bool accent,string? icon)=>new(){Label=label,IsAccent=accent,IsSecondary=!accent,IconSvgSource=icon==null?null:Asset(icon),Margin=new Thickness(8,0,0,0),HorizontalAlignment=HorizontalAlignment.Right};
    private static TextBlock Text(string value,double size=13,bool bold=false)=>new(){Text=value,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Foreground=Muted,Margin=new Thickness(0,0,0,6)};
    private static Border Card(UIElement content)=>new(){Background=Brushes.White,BorderBrush=Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(18),Child=content};
    private void BuildProject()
    {
        var fields=new StackPanel();fields.Children.Add(Text("Project location",16,true));
        var load=Button("Use saved checks…",false,"open_file.svg");
        load.Click+=(_,_)=>
        {
            var picker=new Microsoft.Win32.OpenFileDialog{Title="Choose saved checks",Filter="Saved checks (*.json)|*.json"};
            if(picker.ShowDialog(this)!=true)return;
            try
            {
                var profile=AiProjectValidation.Load(picker.FileName);
                folder.Text=profile.ProjectRoot;target.Text=profile.RelativePath;Detect();
                foreach(var command in profile.Commands)
                {
                    var row=checks[command.Kind];row.Executable.Text=command.Executable;
                    row.Arguments.Text=string.Join("\n",command.Arguments);row.Timeout.Text=command.TimeoutSeconds.ToString();row.Include.IsChecked=true;
                }
                if(profile.UseConfiguredRescan)
                {
                    var rescan=checks[AiCodeCheckKind.TargetedRescan];
                    if(!rescan.NativeReady)throw new System.IO.InvalidDataException("The saved configured rescan is unavailable for this finding. Review scanner settings and the included Rule field.");
                    rescan.Include.IsChecked=true;
                }
                compareFunctionalBaseline.IsChecked=profile.CompareFunctionalBaseline;
                error.Text="";ShowStep(1);
            }
            catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException){error.Text="Could not load saved checks: "+ex.Message;}
        };
        fields.Children.Add(load);
        fields.Children.Add(Text("Use the folder containing the build configuration and the source you want to check."));
        void PathRow(string label,TextBox field,string icon,Action choose)
        {
            fields.Children.Add(Text(label,13,true));var row=new Grid{Margin=new Thickness(0,0,0,18)};
            row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            field.VerticalContentAlignment=VerticalAlignment.Center;field.MinHeight=32;row.Children.Add(field);
            var browse=Button("Browse…",false,icon);browse.Click+=(_,_)=>choose();Grid.SetColumn(browse,1);row.Children.Add(browse);fields.Children.Add(row);
            System.Windows.Automation.AutomationProperties.SetName(field,label);
        }
        PathRow("Project folder",folder,"local_folder.svg",()=>
        {
            var pick=new Microsoft.Win32.OpenFolderDialog{Title="Choose validation project folder"};
            if(pick.ShowDialog(this)==true){folder.Text=pick.FolderName;target.Text="";ClearSuggestions();}
        });
        PathRow("Affected source file",target,"open_file.svg",()=>
        {
            if(!System.IO.Directory.Exists(folder.Text)){error.Text="Choose the project folder first.";return;}
            var pick=new Microsoft.Win32.OpenFileDialog{Title="Choose the affected source file",InitialDirectory=folder.Text,Filter="All source files (*.*)|*.*"};
            if(pick.ShowDialog(this)==true){target.Text=System.IO.Path.GetRelativePath(folder.Text,pick.FileName);Detect();}
        });
        findings.Margin=new Thickness(0,4,0,0);fields.Children.Add(findings);projectPage.Children.Add(Card(fields));
        projectPage.Children.Add(new TextBlock{Text="Automatic suggestions cover selected project types. Other languages can use their own tools under Advanced; security tests need project-specific setup.",Foreground=Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,14,0,0)});
    }
    private void BuildChecks()
    {
        ScrollViewer.SetHorizontalScrollBarVisibility(checkList,ScrollBarVisibility.Disabled);
        checksPage.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(210)});checksPage.ColumnDefinitions.Add(new ColumnDefinition());
        var names=new[]{(AiCodeCheckKind.Syntax,"Syntax / compiler"),(AiCodeCheckKind.ProjectTests,"Project tests"),(AiCodeCheckKind.AttackRegression,"Test the reported attack"),(AiCodeCheckKind.TargetedRescan,"Rescan this finding")};
        foreach(var (kind,name) in names)
        {
            var row=new Check();checks[kind]=row;row.Include.Content=name;row.Include.FontWeight=FontWeights.SemiBold;
            var itemContent=new StackPanel();itemContent.Children.Add(row.Include);row.Status.Margin=new Thickness(20,5,0,0);itemContent.Children.Add(row.Status);
            var item=new ListBoxItem{Content=itemContent,Tag=kind,Padding=new Thickness(10),Margin=new Thickness(0,0,0,5),HorizontalContentAlignment=HorizontalAlignment.Stretch};checkList.Items.Add(item);
            row.Include.Checked+=(_,_)=>{checkList.SelectedItem=item;Status(row);};row.Include.Unchecked+=(_,_)=>Status(row);
            void Edited(){if(!updatingSuggestions){row.CustomEdited=true;row.Availability.Text=AiValidationSetup.IsToolFileAvailable(row.Executable.Text)?"Available · custom command ready for review":"Needs setup · choose an installed tool under Advanced";}Status(row);}
            row.Executable.TextChanged+=(_,_)=>Edited();row.Arguments.TextChanged+=(_,_)=>Edited();row.Timeout.TextChanged+=(_,_)=>Edited();
            row.Panel.Children.Add(Text(name,17,true));row.Hint.Text="Needs your input: choose the tool and command that checks this project. A suggested command alone cannot prove behavior or security.";row.Panel.Children.Add(row.Hint);
            row.Panel.Children.Add(row.Availability);row.Panel.Children.Add(row.ToolInstructions);row.Panel.Children.Add(row.ToolLinks);
            var again=Button("Check again",false,"refresh.svg");again.Margin=new Thickness(0,10,0,0);
            again.Click+=(_,_)=>Detect(preserve:true);row.Panel.Children.Add(again);
            var advanced=new StackPanel();row.Advanced.Content=advanced;row.Panel.Children.Add(row.Advanced);
            advanced.Children.Add(Text("Executable",13,true));
            var toolRow=new Grid{Margin=new Thickness(0,4,0,14)};toolRow.ColumnDefinitions.Add(new ColumnDefinition());toolRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            row.Executable.MinHeight=32;row.Executable.VerticalContentAlignment=VerticalAlignment.Center;toolRow.Children.Add(row.Executable);
            var browse=Button("Browse…",false,"open_file.svg");browse.Click+=(_,_)=>{var pick=new Microsoft.Win32.OpenFileDialog{Title="Choose an installed validation tool",Filter="Executables (*.exe)|*.exe|All files (*.*)|*.*"};if(pick.ShowDialog(this)==true)row.Executable.Text=pick.FileName;};Grid.SetColumn(browse,1);toolRow.Children.Add(browse);advanced.Children.Add(toolRow);
            advanced.Children.Add(Text("Arguments",13,true));advanced.Children.Add(Text("One argument per line; leave out shell quotes.",12));advanced.Children.Add(row.Arguments);
            var time=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,10)};
            var timeLabel=Text("Time limit",13,true);timeLabel.VerticalAlignment=VerticalAlignment.Center;timeLabel.Margin=new Thickness(0,0,12,0);time.Children.Add(timeLabel);time.Children.Add(row.Timeout);time.Children.Add(new TextBlock{Text="seconds (1–120)",Foreground=Muted,Margin=new Thickness(8,4,0,0)});advanced.Children.Add(time);
            if(kind is AiCodeCheckKind.AttackRegression or AiCodeCheckKind.TargetedRescan)
            {
                var requirements=Text(kind==AiCodeCheckKind.AttackRegression?"Original copy: exit nonzero and emit YAI_ATTACK_REPRODUCED. Candidate: exit zero and emit YAI_ATTACK_BLOCKED. Use a real attack regression, not a generic smoke test.":"Use a wrapper for the specific finding. Exit zero and emit YAI_FINDING_CLEARED only when that finding is absent.",12);
                advanced.Children.Add(new Expander{Header="Check requirements",Content=requirements,Margin=new Thickness(0,6,0,0)});
            }
            System.Windows.Automation.AutomationProperties.SetName(row.Executable,name+" executable");System.Windows.Automation.AutomationProperties.SetName(row.Arguments,name+" arguments");System.Windows.Automation.AutomationProperties.SetName(row.Timeout,name+" time limit");
        }
        var choices=new StackPanel();
        var available=Button("Use available checks",false,"check_for_updates.svg");
        available.Margin=new Thickness(0,0,0,10);
        available.ToolTip="Select checks with a detected command and tool. Review the commands before saving; nothing runs yet. Missing checks remain Not run.";
        available.Click+=(_,_)=>
        {
            foreach(var row in checks.Values)row.Include.IsChecked=IsReady(row);
            error.Text="";
            subtitle.Text=checks.Values.Any(r=>r.Include.IsChecked==true)?"Available checks selected. Continue to review the commands; nothing has run yet.":"No ready checks found. Select a check for setup instructions, then Check again after installing its tool.";
        };
        choices.Children.Add(available);choices.Children.Add(checkList);checksPage.Children.Add(choices);
        var detail=Card(new ScrollViewer{Content=editor,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});detail.Margin=new Thickness(14,0,0,0);Grid.SetColumn(detail,1);checksPage.Children.Add(detail);
        checkList.SelectionChanged+=(_,_)=>{if(checkList.SelectedItem is ListBoxItem {Tag:AiCodeCheckKind kind})editor.Content=checks[kind].Panel;};checkList.SelectedIndex=0;
    }
    private static string Purpose(AiCodeCheckKind kind)=>kind switch
    {
        AiCodeCheckKind.Syntax=>"Check whether the proposed code has valid syntax or builds.",
        AiCodeCheckKind.ProjectTests=>"Run the project's existing tests to check intended behavior.",
        AiCodeCheckKind.AttackRegression=>"Check that the reported attack is blocked after the fix.",
        _=>"Check the reporting scanner's result for this specific finding."
    };
    private static bool IsReady(Check row)=>AiValidationSetup.IsToolFileAvailable(row.Executable.Text) || row.NativeReady && string.IsNullOrWhiteSpace(row.Executable.Text);
    private static void Status(Check row)
    {
        var ready=IsReady(row);
        row.Status.Text=ready?(row.Include.IsChecked==true?"Selected · review before running":"Available · not selected"):(row.Include.IsChecked==true?"Needs setup · not ready":"Needs setup · Not run");
    }
    private void ClearSuggestions()
    {
        error.Text="";findings.Text="Choose a source file to see available suggestions.";
        foreach(var (kind,row) in checks){row.Suggestion=null;row.NativeReady=false;row.CustomEdited=false;row.Include.IsChecked=false;row.Executable.Text="";row.Arguments.Text="";row.Hint.Text=Purpose(kind);}
    }
    private void Detect(bool preserve=false)
    {
        var saved=checks.ToDictionary(p=>p.Key,p=>(p.Value.CustomEdited,p.Value.Executable.Text,Args:p.Value.Arguments.Text,Timeout:p.Value.Timeout.Text,Selected:p.Value.Include.IsChecked==true));
        updatingSuggestions=true;
        try
        {
            ClearSuggestions();
            var result=AiValidationSetup.Discover(folder.Text,target.Text);
            var hints=result.ProjectHints.Where(h=>!h.StartsWith("No familiar",StringComparison.Ordinal));
            findings.Text=string.Join("\n",hints)+"\nOn Checks, choose Use available checks or select a check for its setup instructions. Nothing has run yet.";
            foreach(var suggestion in result.Suggestions)
            {
                var row=checks[suggestion.Kind];row.Suggestion=suggestion;row.Executable.Text=suggestion.Executable??"";
                row.Arguments.Text=string.Join("\n",suggestion.Arguments);row.Hint.Text=suggestion.Explanation;
            }
            foreach(var (kind,row) in checks)
            {
                var old=saved[kind];
                if(preserve && old.CustomEdited){row.Executable.Text=old.Text;row.Arguments.Text=old.Args;row.Timeout.Text=old.Timeout;row.CustomEdited=true;}
                if(preserve)row.Include.IsChecked=old.Selected;
                var native=kind==AiCodeCheckKind.TargetedRescan?configuredRescanPlan?.Invoke():null;
                row.NativeReady=native?.Available==true;
                var guide=AiValidationSetup.ToolGuide(kind,target.Text,reportingScanner,row.Suggestion);
                var ready=IsReady(row);
                var found=ready || AiValidationSetup.IsToolFileAvailable(guide.Executable);
                row.Availability.Text=ready?"Available · command ready for review":guide.SetupUrl==null?"Needs project-specific setup":found?guide.Name+" found · check needs setup":guide.Name+" not detected";
                row.ToolInstructions.Text=guide.Instructions+(guide.SetupUrl!=null && !found?" Install using the official setup link, or choose an existing installation under Advanced, then Check again.":"");
                row.ToolLinks.Children.Clear();
                if(guide.SetupUrl is { } url)
                {
                    var link=Button(found?"Official setup instructions":"Install / setup…",false,"open_file.svg");link.Margin=new Thickness(0,4,0,0);link.ToolTip="Open official instructions in your browser: "+url+". No installer is downloaded or run by IntegrityGuard.";
                    link.Click+=(_,_)=>
                    {
                        try{new IntegrityGuard.Desktop.Services.ExternalUriLauncherService().OpenHttpsUri(url);}
                        catch(Exception ex) when(ex is InvalidOperationException or System.ComponentModel.Win32Exception){error.Text="Could not open the official setup page. "+url;}
                    };
                    row.ToolLinks.Children.Add(link);
                }
                if(native!=null && string.IsNullOrWhiteSpace(row.Executable.Text))
                {
                    row.Hint.Text=Purpose(kind);row.ToolInstructions.Text=native.Message;
                    row.Availability.Text=row.NativeReady?"Available · configured reporting scanner":"Configured rescan unavailable";
                }
                Status(row);
            }
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException){error.Text=ex.Message;}
        finally{updatingSuggestions=false;}
    }
    private AiValidationProfile Profile()
    {
        var commands=new List<AiValidationCommand>();
        var native=false;
        foreach(var (kind,row) in checks.Where(p=>p.Value.Include.IsChecked==true))
        {
            if(kind==AiCodeCheckKind.TargetedRescan && row.NativeReady && string.IsNullOrWhiteSpace(row.Executable.Text)){native=true;continue;}
            if(!int.TryParse(row.Timeout.Text,out var seconds))throw new System.IO.InvalidDataException("Enter a time limit between 1 and 120 seconds.");
            if(!System.IO.Path.IsPathRooted(row.Executable.Text) || !System.IO.File.Exists(row.Executable.Text))throw new System.IO.InvalidDataException("Choose the full path of an installed executable for each selected check.");
            commands.Add(new(kind,row.Executable.Text,row.Arguments.Text.Replace("\r\n","\n").Split('\n',StringSplitOptions.RemoveEmptyEntries),seconds));
        }
        return AiValidationSetup.Create(folder.Text,target.Text,commands,native) with {CompareFunctionalBaseline=compareFunctionalBaseline.IsChecked==true};
    }
    private void ShowStep(int value)
    {
        step=value;error.Text="";for(var i=0;i<steps.Count;i++)steps[i].Foreground=i==step?new SolidColorBrush(Color.FromRgb(29,78,216)):Muted;
        subtitle.Text=step switch{0=>"Choose the project and file you want to validate.",1=>"Use available checks, or select a check to see what is missing. Review commands before running.",_=>"Review the selected commands before saving. Nothing runs yet."};
        body.Content=step switch{0=>projectPage,1=>checksPage,_=>reviewScroll};
        back.Visibility=step==0?Visibility.Collapsed:Visibility.Visible;next.Label=step==2?"Save checks…":"Continue";next.IconSvgSource=Asset(step==2?"save_white.svg":"next_change.svg");
    }
    private void Review(AiValidationProfile profile)
    {
        reviewPage.Children.Clear();var summary=new StackPanel();summary.Children.Add(Text("Project",13,true));summary.Children.Add(Text(profile.ProjectRoot));summary.Children.Add(Text("Source file",13,true));summary.Children.Add(Text(profile.RelativePath));reviewPage.Children.Add(Card(summary));
        if(profile.CompareFunctionalBaseline)reviewPage.Children.Add(Text("Functional tests will run on BOTH the original and candidate copies. Both must pass; this executes the selected test command twice."));
        if(profile.UseConfiguredRescan)reviewPage.Children.Add(Text("Configured Semgrep rescan: runs on separate original and proposed copies with current Security settings. The original must reproduce the selected rule/file; incomplete or skipped coverage is not a pass. May access the network."));
        foreach(var command in profile.Commands)
        {
            var card=new StackPanel();card.Children.Add(Text(new AiCodeValidationCheck(command.Kind,AiCodeCheckStatus.NotRun,"").Name+" · "+command.TimeoutSeconds+"s limit",14,true));
            card.Children.Add(new TextBox{Text=command.Executable+"\n"+string.Join("\n",command.Arguments),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily("Consolas"),FontSize=12,MaxHeight=100,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            var border=Card(card);border.Margin=new Thickness(0,10,0,0);reviewPage.Children.Add(border);
        }
        reviewPage.Children.Add(new TextBlock{Text="Unselected checks remain Not run. Save now; run later from Test proposed fix… after confirming the commands.",Foreground=Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,0)});
    }
    private void Advance()
    {
        try
        {
            if(step==0){AiValidationSetup.Discover(folder.Text,target.Text);ShowStep(1);return;}
            var profile=Profile();
            if(step==1){Review(profile);ShowStep(2);return;}
            var pick=new Microsoft.Win32.SaveFileDialog{Title="Save checks for this fix",FileName="yai-validation.json",Filter="Validation profile (*.json)|*.json",DefaultExt=".json"};
            if(pick.ShowDialog(this)!=true)return;
            AiValidationSetup.Save(pick.FileName,profile);SavedProfilePath=pick.FileName;DialogResult=true;
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException){error.Text=ex.Message;}
    }
}
