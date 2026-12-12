using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Converters;

public sealed class ViewModelTemplateSelector : DataTemplateSelector
{
    public DataTemplate? DashboardTemplate { get; set; }
    public DataTemplate? MonitoredFoldersTemplate { get; set; }
    public DataTemplate? BaselinesTemplate { get; set; }
    public DataTemplate? ScansTemplate { get; set; }
    public DataTemplate? RestoreTemplate { get; set; }
    public DataTemplate? SettingsTemplate { get; set; }
    public DataTemplate? HelpTemplate { get; set; }
    public DataTemplate? ReportsTemplate { get; set; }
    public DataTemplate? VulnerabilitiesTemplate { get; set; }
    public DataTemplate? AuditLogTemplate { get; set; }
    public DataTemplate? PlaceholderTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        return item switch
        {
            DashboardViewModel => DashboardTemplate,
            MonitoredFoldersViewModel => MonitoredFoldersTemplate,
            BaselinesViewModel => BaselinesTemplate,
            ScansViewModel => ScansTemplate,
            RestoreViewModel => RestoreTemplate,
            SettingsViewModel => SettingsTemplate,
            HelpViewModel => HelpTemplate,
            ReportsViewModel => ReportsTemplate,
            VulnerabilitiesViewModel => VulnerabilitiesTemplate,
            AuditLogViewModel => AuditLogTemplate,
            PlaceholderPageViewModel => PlaceholderTemplate,
            _ => PlaceholderTemplate
        };
    }
}
