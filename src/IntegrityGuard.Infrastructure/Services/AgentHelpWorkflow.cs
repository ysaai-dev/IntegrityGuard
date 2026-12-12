using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public enum AgentHelpTask { None, Clarify, StartService, ConfigureJob, RunJob, Overview, BeforeScanning }

/// <summary>Keep the three distinct Agent operations out of the Desktop scanning workflow.</summary>
public static class AgentHelpWorkflow
{
    public const string Clarification = "Do you mean start the Agent service, configure a scheduled job, or run an existing Agent job now? Open Settings → Agent for those actions. Desktop Scan Now is a separate workflow.";

    public static AgentHelpTask Classify(string question)
    {
        var text = question.ToLowerInvariant();
        bool Has(string pattern) => Regex.IsMatch(text, pattern);
        if (Has(@"\bbefore scanning\b")) return AgentHelpTask.BeforeScanning;
        if (!Has(@"\bagent\b|\bjobs?\b") || Has(@"\b(fail\w*|error\w*|history|details|inspect|missing|stopped|stop|remove|delete|versus|vs|difference|why|not)\b"))
            return AgentHelpTask.None;
        if (Has(@"\bhow\b.*\bagent\b.*\bworks?\b|\bwhat\b.*\bagent\b.*\bdo\b")) return AgentHelpTask.Overview;
        if (Has(@"\b(add|create|configure|schedule|setup|nightly)\b|\bset\s+up\b") && !Has(@"\brun\b.*\b(now|immediately)\b"))
            return AgentHelpTask.ConfigureJob;
        if (Has(@"\bjobs?\b") && Has(@"\b(run|execute|trigger|launch)\b")) return AgentHelpTask.RunJob;
        if (Has(@"\bagent\b") && Has(@"\b(start|install)\b|\bservice\b.*\b(run|launch)\b|\b(run|launch)\b.*\bservice\b"))
            return AgentHelpTask.StartService;
        return Has(@"\bagent\b") && Has(@"\b(run|launch|use)\b") ? AgentHelpTask.Clarify : AgentHelpTask.None;
    }

    public static string? Title(AgentHelpTask task) => task switch
    {
        AgentHelpTask.StartService => "Start or install the Windows Agent service",
        AgentHelpTask.ConfigureJob => "Configure an Agent scheduled job",
        AgentHelpTask.RunJob => "Run an existing Agent job now",
        AgentHelpTask.Clarify => "Choose the intended Agent action",
        AgentHelpTask.Overview => "Agent scheduled jobs and unattended overnight scans",
        AgentHelpTask.BeforeScanning => "Before scanning: Local files or FTP download",
        _ => null
    };

    public static string Requirements(AgentHelpTask task) => task switch
    {
        AgentHelpTask.BeforeScanning => "Explain the Before scanning dropdown: Local files scans the existing working copy; FTP download fetches remote files first using Saved FTP profile and Remote root. This control never creates or replaces a baseline. Do not confuse the dropdown with baseline prerequisites.",
        AgentHelpTask.StartService => "Task: start the Windows Agent service. Explain that it is normally installed during IntegrityGuard setup. Check Settings → Agent: use Install Agent only if shown for a missing service, Start Agent only if shown for a stopped service, then check status. If already Running (including development), no installation/start step is needed. Do not add Desktop scanning steps.",
        AgentHelpTask.ConfigureJob => "Task: configure a scheduled Agent job. State the active baseline and running Agent prerequisites, Add job (or Edit), Before scanning (Local files versus FTP download; FTP needs Saved FTP profile and Remote root), schedule, Run this job automatically, and Save job. Explain downloads do not replace the baseline. Use the exact control names. Check View details after a test run. Do not substitute Desktop scanning.",
        AgentHelpTask.RunJob => "Task: run a saved Agent job now. Your answer MUST mention: active baseline prerequisite; Settings → Agent and running service; select the saved job; Run job now; View details to check completion/history. Use those exact control names. Do not substitute Desktop scanning or stop after starting the service.",
        _ => ""
    };

    public static bool IsCompleteAnswer(AgentHelpTask task, string answer)
    {
        if (task is AgentHelpTask.None or AgentHelpTask.Clarify or AgentHelpTask.Overview) return true;
        // This deliberately narrow check is not a general factuality or safety verifier.
        // Reject even a validly cited answer that substitutes a different UI action.
        if (answer.Contains("Scan Now", StringComparison.OrdinalIgnoreCase)) return false;
        string[] required = task switch
        {
            AgentHelpTask.StartService => ["Settings", "Agent", "Start Agent"],
            AgentHelpTask.ConfigureJob => ["Add job", "Save job", "automatically", "baseline", "Before scanning"],
            AgentHelpTask.RunJob => ["Run job now", "View details", "baseline"],
            AgentHelpTask.BeforeScanning => ["Local files", "FTP download"],
            _ => []
        };
        return required.All(term => answer.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
