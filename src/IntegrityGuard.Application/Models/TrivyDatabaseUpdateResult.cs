namespace IntegrityGuard.Application.Models;

public sealed class TrivyDatabaseUpdateResult
{
    public required TrivyDatabaseUpdateOutcome Outcome { get; init; }

    public string? Message { get; init; }

    public DateTime? CompletedUtc { get; init; }

    public static TrivyDatabaseUpdateResult Skipped(string message) =>
        new() { Outcome = TrivyDatabaseUpdateOutcome.Skipped, Message = message };

    public static TrivyDatabaseUpdateResult Failed(string message) =>
        new() { Outcome = TrivyDatabaseUpdateOutcome.Failed, Message = message };

    public static TrivyDatabaseUpdateResult Succeeded(string? message = null, DateTime? completedUtc = null) =>
        new()
        {
            Outcome = TrivyDatabaseUpdateOutcome.Succeeded,
            Message = message,
            CompletedUtc = completedUtc ?? DateTime.UtcNow
        };
}

public enum TrivyDatabaseUpdateOutcome
{
    Succeeded,
    Skipped,
    Failed
}
