using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Infrastructure.Services;
using System.Collections.ObjectModel;

namespace IntegrityGuard.Desktop.Views;

public partial class AiFindingContextDialog : Window
{
    private readonly ObservableCollection<FieldChoice> _choices;
    private readonly string? _root;
    private readonly string? _path;
    private readonly int? _line;
    private readonly bool _isScan;
    private bool _codeLoading;
    private bool _autoReadStarted;
    private bool _previewClosed;
    public AiFindingContext? ApprovedContext { get; private set; }
    public AiFindingContextDialog(AiFindingContext snapshot, string? root = null, string? path = null, int? line = null)
    {
        InitializeComponent();
        _isScan = snapshot.IsScan;
        if (_isScan)
        {
            Title = "Share scan results with Ask yAI";
            HeadingText.Text = "Review the selected scan and file change";
            PrivacyText.Text = "Only checked details will be sent to local Ollama when you ask. The File changes list includes relative paths and is selected by default for per-file summaries. Review it and uncheck it to exclude it. Separate folder-name/path fields remain unchecked by default. No file contents, absolute roots or raw scan output are loaded.";
            CodeStatus.Visibility = Visibility.Collapsed;
        }
        _root = root; _path = path; _line = line;
        _choices = new(snapshot.Fields.Select(f => new FieldChoice(f.Name, f.Value) { Include = _isScan ? f.Name is not ("Relative path" or "Previous relative path" or "Folder name") : f.Name != "Relative path" }));
        DataContext = _choices;
        Loaded += async (_, _) =>
        {
            if (_autoReadStarted || _isScan) return;
            _autoReadStarted = true;
            await LoadCodeAsync();
        };
        Closed += (_, _) => _previewClosed = true;
    }
    private async void LoadCode_Click(object sender, RoutedEventArgs e)
        => await LoadCodeAsync();
    private async Task LoadCodeAsync()
    {
        if (_codeLoading || _previewClosed) return;
        if (_root == null || _path == null)
        { CodeStatus.Text = "No affected file path is available. You can still attach the selected finding details."; return; }
        _codeLoading = true;
        LoadCodeButton.IsEnabled = false;
        CodeStatus.Text = "Reading a limited excerpt from the selected finding file…";
        try
        {
            var excerpt = await Task.Run(() => FindingCodeExcerpt.Read(_root, _path, _line));
            if (_previewClosed) return;
            _choices.Add(new FieldChoice("Code excerpt", excerpt));
            LoadCodeButton.Visibility = Visibility.Collapsed;
            CodeStatus.Text = "Excerpt loaded and selected below. Review it for secrets and uncheck Code excerpt if you do not want to share it. No model request has been sent.";
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            if (_previewClosed) return;
            CodeStatus.Text = "Code excerpt unavailable: " + ex.Message + " You can still attach the finding details.";
            LoadCodeButton.Visibility = Visibility.Visible;
            LoadCodeButton.IsEnabled = true;
        }
        finally { _codeLoading = false; }
    }
    private void Attach_Click(object sender, RoutedEventArgs e)
    {
        var fields = _choices.Where(c => c.Include).Select(c => new AiFindingField(c.Name, c.Value));
        var approved = _isScan ? AiFindingContext.CreateScan(fields) : AiFindingContext.Create(fields);
        if (approved.Fields.Count == 0) { AppMessageBox.Show("Select at least one detail, or Cancel.", "Finding context", owner: this); return; }
        ApprovedContext = approved;
        DialogResult = true;
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    public sealed class FieldChoice(string name, string value)
    {
        public string Name { get; } = name;
        public string Value { get; } = value;
        public bool Include { get; set; } = name != "Relative path";
    }
}
