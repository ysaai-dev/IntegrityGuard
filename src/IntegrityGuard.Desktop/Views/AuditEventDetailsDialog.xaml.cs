using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class AuditEventDetailsDialog : Window
{
    public AuditEventDetailsDialog(string eventName, string body)
    {
        InitializeComponent();
        EventHeading.Text = eventName;
        DetailsText.Text = body;
    }
}
