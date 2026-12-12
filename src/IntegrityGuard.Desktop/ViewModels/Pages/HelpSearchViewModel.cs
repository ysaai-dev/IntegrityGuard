using System.Collections.ObjectModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Desktop.Help;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class HelpSearchViewModel : ViewModelBase
{
    private static readonly string[] FeaturedKeys =
    [
        "task-27", // Get and activate a license.
        "task-01", // Install.
        "task-10", // Add folder.
        "task-03", // Create baseline.
        "task-02", // Scan.
        "task-23", // Fix and verify.
        "task-17", // Restore.
        "task-43"  // Support.
    ];

    private readonly IReadOnlyList<HelpTopicRowViewModel> _allTopics;

    public HelpSearchViewModel()
    {
        _allTopics = FieldHelpProvider.GetAllTopics()
            .OrderBy(static pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(static pair => new HelpTopicRowViewModel(
                pair.Key,
                HelpTopicFormatting.FormatGroupName(pair.Key),
                HelpTopicFormatting.FormatTitle(pair.Key),
                pair.Value,
                HelpTopicFormatting.FormatPreview(pair.Value)))
            .Concat(ProductQuestionBank.Load().Select(static topic => new HelpTopicRowViewModel(
                topic.Id, ProductHelpDiscovery.Group(topic.Id), topic.Title, topic.Answer,
                HelpTopicFormatting.FormatPreview(topic.Answer), string.Join(" ", topic.Questions))))
            .ToList();

        FilteredTopics = [];
        TopicsView = CollectionViewSource.GetDefaultView(FilteredTopics);
        TopicsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(HelpTopicRowViewModel.GroupName)));
        Groups =
        [
            .. _allTopics.Select(topic => topic.GroupName).Distinct()
                .Select(name => new HelpGroupFilterViewModel(name))
        ];
        ApplyFilter();
    }

    public ObservableCollection<HelpTopicRowViewModel> FilteredTopics { get; }

    public System.ComponentModel.ICollectionView TopicsView { get; }

    public ObservableCollection<HelpGroupFilterViewModel> Groups { get; }

    public int TopicCount => _allTopics.Count;

    public bool ShowBrowsePrompt =>
        string.IsNullOrWhiteSpace(SearchText) && SelectedGroup is null;

    public bool ShowNoResults =>
        !ShowBrowsePrompt && FilteredTopics.Count == 0;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string? _selectedGroup;

    [ObservableProperty]
    private HelpTopicRowViewModel? _selectedTopic;

    partial void OnSearchTextChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && SelectedGroup is not null)
        {
            SelectedGroup = null;
            return;
        }

        ApplyFilter();
    }

    partial void OnSelectedGroupChanged(string? value)
    {
        foreach (var group in Groups)
        {
            group.IsSelected = string.Equals(group.Name, value, StringComparison.OrdinalIgnoreCase);
        }

        ApplyFilter();
    }

    [RelayCommand]
    private void SelectGroup(string? groupName)
    {
        SelectedGroup = string.Equals(SelectedGroup, groupName, StringComparison.OrdinalIgnoreCase)
            ? null
            : groupName;
    }

    [RelayCommand]
    private void OpenUserGuide()
    {
        if (!UserGuideLauncher.TryOpen(out var error))
        {
            AppMessageBox.Show(
                error,
                "User guide",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
        }
    }

    [RelayCommand]
    private void OpenSelectedTopic()
    {
        if (SelectedTopic is not null)
        {
            OpenTopic(SelectedTopic);
        }
    }

    [RelayCommand]
    private void OpenTopic(HelpTopicRowViewModel? topic)
    {
        if (topic is null)
        {
            return;
        }

        var dialog = new HelpTopicDialog(topic.Key, topic.Description, topic.Title)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };
        dialog.ShowDialog();
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        IEnumerable<HelpTopicRowViewModel> matches = _allTopics;

        if (ShowBrowsePrompt)
        {
            matches = FeaturedKeys
                .Select(key => _allTopics.FirstOrDefault(topic =>
                    topic.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
                .OfType<HelpTopicRowViewModel>();
        }
        else
        {
            if (!string.IsNullOrEmpty(SelectedGroup))
            {
                matches = matches.Where(topic =>
                    topic.GroupName.Equals(SelectedGroup, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(query))
            {
                var preferredTitle = ProductHelpDiscovery.PreferredTitle(query);
                matches = matches.Select(topic => new
                    {
                        Topic = topic,
                        Score = ProductHelpDiscovery.SearchScore(query, topic.Title, topic.Description,
                            topic.SearchTerms, topic.Key, topic.GroupName, preferredTitle)
                    })
                    .Where(match => match.Score > 0)
                    .OrderByDescending(match => match.Score)
                    .ThenBy(match => match.Topic.Title, StringComparer.OrdinalIgnoreCase)
                    .Select(match => match.Topic);
            }
        }

        FilteredTopics.Clear();
        foreach (var item in matches)
        {
            FilteredTopics.Add(item);
        }

        TopicsView.Refresh();
        OnPropertyChanged(nameof(ShowBrowsePrompt));
        OnPropertyChanged(nameof(ShowNoResults));
    }
}

public sealed partial class HelpGroupFilterViewModel(string name) : ViewModelBase
{
    public string Name { get; } = name;

    [ObservableProperty]
    private bool _isSelected;
}
