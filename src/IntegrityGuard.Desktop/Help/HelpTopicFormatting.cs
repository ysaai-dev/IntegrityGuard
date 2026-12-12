namespace IntegrityGuard.Desktop.Help;

public static class HelpTopicFormatting
{
    private static readonly Dictionary<string, string> PlainTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        [FieldHelpTopics.MonitoredFolderName] = "Folder name",
        [FieldHelpTopics.MonitoredFolderPath] = "Folder path",
        [FieldHelpTopics.MonitoredFolderStoreCopies] = "Store baseline copies",
        [FieldHelpTopics.MonitoredFolderExclusions] = "Extra exclusions",
        [FieldHelpTopics.FtpHost] = "Server address",
        [FieldHelpTopics.FtpPort] = "Port",
        [FieldHelpTopics.FtpUsername] = "Username",
        [FieldHelpTopics.FtpPassword] = "Password",
        [FieldHelpTopics.FtpPassiveMode] = "Passive mode",
        [FieldHelpTopics.FtpFtps] = "FTPS",
        [FieldHelpTopics.FtpRemoteFolder] = "Remote folder",
        [FieldHelpTopics.FtpLocalDestination] = "Save folder",
        [FieldHelpTopics.FtpDownloadExclusions] = "Folders to skip",
        [FieldHelpTopics.FtpMonitorName] = "Monitored folder name",
        [FieldHelpTopics.FtpMonitorExclusions] = "Extra scan exclusions",
        [FieldHelpTopics.GitHubRepositoryUrl] = "Repository address",
        [FieldHelpTopics.GitHubBranch] = "Branch",
        [FieldHelpTopics.GitHubLocalFolder] = "Save folder",
        [FieldHelpTopics.GitHubDownloadExclusions] = "Folders to skip",
        [FieldHelpTopics.GitHubMonitoredFolderName] = "Monitored folder name",
        [FieldHelpTopics.GitHubStoreBaselineCopies] = "Baseline and restore copies"
    };

    public static string FormatGroupName(string topicKey)
    {
        var prefix = topicKey.Split('.', 2)[0];
        return prefix switch
        {
            "Ftp" => "FTP",
            "MonitoredFolder" => "Monitored folders",
            "GitHub" => "GitHub",
            _ => string.IsNullOrWhiteSpace(prefix) ? "Help" : prefix
        };
    }

    public static string FormatTitle(string topicKey)
    {
        if (string.IsNullOrWhiteSpace(topicKey))
        {
            return "Help topic";
        }

        if (PlainTitles.TryGetValue(topicKey, out var plain))
        {
            return plain;
        }

        var parts = topicKey.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return topicKey;
        }

        return HumanizeSegment(parts[^1]);
    }

    public static string FormatPreview(string description, int maxLength = 160)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return string.Empty;
        }

        var oneLine = description.ReplaceLineEndings(" ").Trim();
        if (oneLine.Length <= maxLength)
        {
            return oneLine;
        }

        return oneLine[..(maxLength - 1)].TrimEnd() + "…";
    }

    private static string HumanizeSegment(string segment) =>
        segment.Replace('_', ' ');
}
