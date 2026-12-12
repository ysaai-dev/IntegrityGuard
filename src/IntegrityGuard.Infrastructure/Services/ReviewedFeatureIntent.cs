using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Complete help intent plus a recognized feature; never strips user evidence.</summary>
public static class ReviewedFeatureIntent
{
    private sealed record Feature(string Location, string? Setup, string? Update,
        string SetupVerbs = "add|configure|setup|set up", string UpdateVerbs = "update|change|edit|modify");

    private static readonly IReadOnlyDictionary<string, Feature> Features = BuildFeatures();

    private static IReadOnlyDictionary<string, Feature> BuildFeatures()
    {
        var features = new Dictionary<string, Feature>(StringComparer.Ordinal);
        void Add(string names, Feature feature)
        {
            foreach (var name in names.Split('|')) features.Add(name, feature);
        }
        Add("smtp|smtp server|smtp settings|smtp configuration|email|email settings|email notifications",
            new("Settings Email fields: SMTP, sender, recipients and optional setup",
                "Email notifications: configure SMTP and send test email",
                "Save email settings, blank passwords and Agent credential access"));
        Add("agent schedule|agent scheduling|agent job|agent jobs|scheduled job|scheduled jobs",
            new("Settings Agent Jobs tab: service status, next run and conflicts",
                "Configure an Agent scheduled job", "Agent job editor controls: local files, FTP and schedule fields",
                "add|create|configure|setup|set up|schedule"));
        Add("ftp profile|ftp profiles|ftp connection",
            new("Settings Sources: shared profiles, linked folders and deletion",
                "FTP profile editor: fields, blank password and Save", "FTP profile editor: fields, blank password and Save",
                "add|create|configure|setup|set up"));
        Add("github profile|github profiles|github connection",
            new("Settings Sources: shared profiles, linked folders and deletion",
                "GitHub profile editor: access mode, saved tokens and Test connection",
                "GitHub profile editor: access mode, saved tokens and Test connection",
                "add|create|configure|setup|set up"));
        Add("folder|monitored folder|monitored folders|local folder",
            new("Monitored Folders table, selection, refresh and paging",
                "Add a monitored folder or directory", null, "add|create|configure|setup|set up"));
        Add("baseline|baselines",
            new("Baselines page: snapshots, active reference and table columns",
                "Create a baseline", "Review file changes and create a reviewed baseline",
                "add|create|capture|setup|set up", "update|change|replace"));
        Add("monitoring exclusions|download exclusions",
            new("Monitoring exclusions versus download exclusions", "Monitoring exclusions versus download exclusions",
                "Monitoring exclusions versus download exclusions"));
        Add("license|license key|license settings",
            new("Settings License controls: key, Activate license and Refresh status",
                "Activate license, expired key or invalid license",
                "Settings License controls: key, Activate license and Refresh status",
                "add|activate|configure|setup|set up", "update|change|replace"));
        Add("ai|local ai|ollama|local runtime",
            new("Settings Ask yAI Setup: runtime check, installer and startup",
                "Local AI setup and models", null, "add|install|configure|setup|set up"));
        Add("model|ai model|local model|models|ai models",
            new("System and models controls: download, update, select and remove",
                "System and models controls: download, update, select and remove",
                "System and models controls: download, update, select and remove",
                "add|install|download|configure|setup|set up", "update|change|select|switch"));
        Add("scanner|scanners|security scanner|security scanners|trivy|semgrep|dependency check",
            new("Security scanner status, installation and Use in scans",
                "Install security scanners: Trivy, Semgrep, Dependency-Check",
                "Security data Update controls: Trivy versus Dependency-Check",
                "add|install|configure|setup|set up", "update"));
        Add("desktop notifications|tray notifications|desktop alerts",
            new("Agent Desktop behavior: tray preference and completion notifications",
                "Agent Desktop behavior: tray preference and completion notifications",
                "Agent Desktop behavior: tray preference and completion notifications"));
        return features;
    }

    public static string? ResolveTitle(string question)
    {
        var text = ProductQuestionBank.NormalizeQuestion(question);
        text = Regex.Replace(text, @"^please | please$", "");
        // Location-only requests have no implied configuration change.
        var location = Regex.Match(text, @"^where (?:is|are|do i find|can i find|to find|do i open|can i open)(?: the| my)? (?<feature>.+)$");
        if (location.Success && Features.TryGetValue(location.Groups["feature"].Value, out var located))
            return located.Location;
        var request = Regex.Match(text,
            @"^(?:(?<kind>how|where) (?:to|do i|can i)|(?:can|could) you (?:please )?(?:show|tell) me how to|i (?:want|need) to) (?<verb>set up|[a-z]+)(?: the| my| a| an)? (?<feature>.+)$");
        if (!request.Success || !Features.TryGetValue(request.Groups["feature"].Value, out var feature)) return null;
        var verb = request.Groups["verb"].Value;
        var setup = feature.Setup != null && feature.SetupVerbs.Split('|').Contains(verb);
        var update = feature.Update != null && feature.UpdateVerbs.Split('|').Contains(verb);
        if (!setup && !update) return null;
        return request.Groups["kind"].Value == "where" ? feature.Location : setup ? feature.Setup : feature.Update;
    }
}
