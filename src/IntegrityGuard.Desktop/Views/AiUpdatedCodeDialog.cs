using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IntegrityGuard.Desktop.Controls;

namespace IntegrityGuard.Desktop.Views;
public sealed class AiUpdatedCodeDialog:Window
{
    public AiUpdatedCodeDialog(string excerpt)
    {
        Title="Update attached code";Width=850;Height=580;MinWidth=500;MinHeight=350;MaxHeight=SystemParameters.WorkArea.Height*0.9;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var layout=new DockPanel{Margin=new Thickness(18)};
        var notice=new TextBlock{Text="This is the latest code from your file. Choose Include updated code to let yAI use it for your next question. Including clears the previous answer, conversation and proposal. Your file is unchanged; nothing is sent until you press Ask.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(notice,Dock.Top);layout.Children.Add(notice);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        var cancel=new IconTextButton{Label="Cancel",IsSecondary=true,IsCancel=true,Margin=new Thickness(0,0,8,0)};
        var include=new IconTextButton{Label="Include updated code",IconSvgSource="pack://application:,,,/IntegrityGuard;component/Assets/add_white.svg"};include.Click+=(_,_)=>DialogResult=true;
        actions.Children.Add(cancel);actions.Children.Add(include);DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
        layout.Children.Add(new TextBox{Text=excerpt,IsReadOnly=true,AcceptsReturn=true,VerticalContentAlignment=VerticalAlignment.Top,Padding=new Thickness(10),Background=Brushes.White,FontFamily=new FontFamily("Consolas"),FontSize=12,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto});Content=layout;
    }
}
