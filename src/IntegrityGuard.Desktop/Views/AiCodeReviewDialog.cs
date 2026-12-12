using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Documents;
using System.Text.RegularExpressions;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Controls;

namespace IntegrityGuard.Desktop.Views;

public sealed class AiCodeReviewDialog : Window
{
    public bool ContinueToChecks {get;private set;}
    public AiCodeReviewDialog(AiCodeProposalReview review, bool limitedEvidence,bool advancedValidation=false)
    {
        Title = "Review proposed code"; Width = 1050; Height = 650; MinWidth = 620; MinHeight = 350;
        MaxHeight = SystemParameters.WorkArea.Height * 0.9; MaxWidth = SystemParameters.WorkArea.Width * 0.95;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var grid = new Grid { Margin = new Thickness(18) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var notice = new TextBlock { Text = "Left: approved snapshot. Red marks removed or changed original lines. Right: complete replacement block. Green marks added or changed replacement lines. The two panes have independent line numbers; they are not editing instructions. Copying does not change files. Review preserved behavior and test on a copy."
            + (limitedEvidence ? " The original evidence is limited; check the full relevant code." : "") + "\n" + review.ValidationLabel + "\n" + review.ValidationSummary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) };
        notice.ToolTip = string.Join("\n", review.ValidationChecks.Select(check => check.Name + ": " + check.StatusText + " — " + check.Detail));
        var header=new StackPanel{Margin=new Thickness(0,0,0,10)};
        header.Children.Add(new TextBlock{Text=review.ValidationLabel,FontSize=15,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)});
        grid.Children.Add(header);
        var columns = new Grid(); Grid.SetIsSharedSizeScope(columns,true); Grid.SetRow(columns, 1);
        columns.ColumnDefinitions.Add(new ColumnDefinition()); columns.ColumnDefinitions.Add(new ColumnDefinition());
        var extracted=IntegrityGuard.Infrastructure.Services.AiCodeGeneration.ExtractCode(review.OriginalExcerpt);
        var numbered = Regex.Matches(extracted.Code==review.OriginalExcerpt?"":review.OriginalExcerpt, @"(?m)^(\d+): ?(.*)\r?$");
        var original = numbered.Count > 0
            ? string.Join("\n", numbered.Select(m => m.Groups[2].Value.TrimEnd('\r')))
            : review.OriginalExcerpt;
        var firstLine = numbered.Count > 0 ? int.Parse(numbered[0].Groups[1].Value) : 1;
        if (numbered.Count > 0)
            notice.Text += "\n" + string.Join(" ", review.OriginalExcerpt.Replace("\r", "").Split('\n')
                .Where(line => line.Length > 0 && !Regex.IsMatch(line, @"^\d+:")));
        var originalLineCount = original.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Length;
        var replacementLineCount = review.ProposedCode.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Length;
        var scope = numbered.Count > 0
            ? $"Replacement scope: original file lines {firstLine}–{firstLine + originalLineCount - 1} → the entire right-hand block ({replacementLineCount} lines)."
            : $"Replacement scope: the entire approved excerpt → the entire right-hand block ({replacementLineCount} lines).";
        notice.Text += "\n\n" + scope + " Right-hand line numbers start at 1. Copy replacement copies all right-hand code without display numbers or +/− markers. Check that forms, links and other intended behavior remain.";
        var panes=new List<RichTextBox>();
        var synchronizing=false;
        var diff = SideBySideDiffBuilder.Diff(original, review.ProposedCode, ignoreWhiteSpace: false, ignoreCase: false);
        var pageWidth=Math.Max(450,diff.OldText.Lines.Concat(diff.NewText.Lines).Select(line=>new FormattedText(line.Text??"",System.Globalization.CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,new Typeface("Consolas"),13,Brushes.Black,VisualTreeHelper.GetDpi(this).PixelsPerDip).WidthIncludingTrailingWhitespace).DefaultIfEmpty(0).Max()+110);
        var removed=diff.OldText.Lines.Count(l=>l.Type is ChangeType.Deleted or ChangeType.Modified);
        var added=diff.NewText.Lines.Count(l=>l.Type is ChangeType.Inserted or ChangeType.Modified);
        var changes=$"{removed} original line(s) removed/changed; {added} replacement line(s) added/changed.";
        notice.Text += "\n"+changes+" Blank rows align changes; scrolling is synchronized.";
        header.Children.Add(new TextBlock{Text=scope+$"\nChanged lines: {removed} original / {added} replacement. Red → green.",TextWrapping=TextWrapping.Wrap});
        header.Children.Add(new Expander{Header="How to read this comparison",Margin=new Thickness(0,6,0,0),Content=new ScrollViewer{Content=notice,MaxHeight=140,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
        AddPane(numbered.Count > 0 ? "Original file lines — approved snapshot" : "Original excerpt lines — approved snapshot", diff.OldText.Lines, 0, firstLine);
        AddPane(review.ValidationState == AiCodeValidationState.ValidatedForFinding ? "Proposed replacement — validated within tested scope" : "Proposed replacement — validation incomplete", diff.NewText.Lines, 1, 1);
        grid.Children.Add(columns);
        var close = new IconTextButton { Label = "Close", IsSecondary = true, IsCancel = true };
        close.Click += (_, _) => Close();
        var copy = new IconTextButton
        {
            Label = "Copy replacement", IsSecondary = true,
            IconSvgSource = "pack://application:,,,/Assets/copy_version.svg",
            IsEnabled = review.ValidationState != AiCodeValidationState.Rejected && !review.NeedsCompletion,
            Margin = new Thickness(0,0,8,0),
            ToolTip = "Copy the entire right-hand replacement code without line numbers or diff markers. This does not edit files or verify the fix."
        };
        var copyStatus = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0,0,12,0), Foreground = new SolidColorBrush(Color.FromRgb(21,128,61)) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(copyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        copy.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(review.ProposedCode);
                copy.Label = "Copied";
                copyStatus.Foreground = new SolidColorBrush(Color.FromRgb(21,128,61));
                copyStatus.Text = "Copied to clipboard. No files changed.";
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                copy.Label = "Copy replacement";
                copyStatus.Foreground = Brushes.Firebrick;
                copyStatus.Text = "Couldn’t copy to the clipboard. Try again.";
            }
        };
        var footer = new Grid { Margin = new Thickness(0,12,0,0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition());
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(copyStatus);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var next=new IconTextButton{Label=advancedValidation?"Continue to checks":"Continue to apply",IsAccent=true,IconSvgSource="pack://application:,,,/Assets/next_change.svg",Margin=new Thickness(0,0,8,0),IsEnabled=!review.NeedsCompletion && !review.ValidationChecks.Any(c=>c.Kind==AiCodeCheckKind.SourceIntegrity && c.Status==AiCodeCheckStatus.Failed),ToolTip="Continue the selected workflow. No file is changed by this button; applying requires a separate confirmation."};
        next.Click+=(_,_)=>{ContinueToChecks=true;Close();};actions.Children.Add(next);
        actions.Children.Add(copy); actions.Children.Add(close); Grid.SetColumn(actions,1); footer.Children.Add(actions);
        Grid.SetRow(footer,2); grid.Children.Add(footer);
        Content = grid; KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        void AddPane(string heading, IEnumerable<DiffPiece> lines, int column, int lineNumber)
        {
            var pane = new Grid { Margin = new Thickness(column == 0 ? 0 : 8,0,column == 0 ? 8 : 0,0) };
            pane.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto,SharedSizeGroup="CodePaneHeading"});
            pane.RowDefinitions.Add(new RowDefinition());
            var label = new TextBlock { Text = heading, TextWrapping=TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,0,0,8) };
            pane.Children.Add(label);
            var lineList = lines.ToList();
            var document = new FlowDocument { PagePadding = new Thickness(10), FontFamily = new FontFamily("Consolas"), FontSize = 13,
                PageWidth = pageWidth };
            foreach (var line in lineList)
            {
                var blank=line.Type==ChangeType.Imaginary;
                var changed = !blank && line.Type != ChangeType.Unchanged;
                var marker = changed ? (column == 0 ? "− " : "+ ") : "  ";
                var number=blank?"":(lineNumber++).ToString();
                var paragraph = new Paragraph(new Run(blank?" ":$"{marker}{number}: {line.Text}"))
                {
                    Margin = new Thickness(0), LineHeight = 18, LineStackingStrategy=LineStackingStrategy.BlockLineHeight,
                    Background = changed ? new SolidColorBrush(column == 0 ? Color.FromRgb(255, 226, 226) : Color.FromRgb(220, 252, 231)) : Brushes.Transparent,
                    Foreground = Brushes.Black
                };
                document.Blocks.Add(paragraph);
            }
            var text = new RichTextBox(document) { IsReadOnly = true, Background = Brushes.White,
                VerticalContentAlignment = VerticalAlignment.Top,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
            System.Windows.Automation.AutomationProperties.SetName(text,heading);
            panes.Add(text);
            text.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((_,e)=>
            {
                if(synchronizing || (e.VerticalChange==0 && e.HorizontalChange==0))return;
                synchronizing=true;
                try{foreach(var other in panes.Where(p=>p!=text)){other.ScrollToVerticalOffset(e.VerticalOffset);other.ScrollToHorizontalOffset(e.HorizontalOffset);}}
                finally{synchronizing=false;}
            }));
            Grid.SetRow(text,1);pane.Children.Add(text); Grid.SetColumn(pane,column); columns.Children.Add(pane);
        }
    }
}
