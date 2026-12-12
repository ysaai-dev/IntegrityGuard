using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class AskAiWindow : Window
{
    public AskAiWindow()
    {
        InitializeComponent();
        // Keep the larger default usable on smaller displays and scaled desktops.
        var workArea = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, workArea.Width);
        MinHeight = Math.Min(MinHeight, workArea.Height);
        Width = Math.Min(Width, workArea.Width);
        Height = Math.Min(Height, workArea.Height);
        Activated+=async(_,_)=>{if(DataContext is IntegrityGuard.Desktop.ViewModels.Pages.AskAiViewModel vm)await vm.CheckContextFreshnessAsync();};
    }
}
