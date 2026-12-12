using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public static class RestoreOutcomePresentation
{
    public static string Summary(RestoreOperation operation, bool revert = false)
    {
        var action = revert ? "Revert" : "Restore";
        return operation.Status == OperationStatus.Completed
            ? $"{action} completed: {operation.FilesRestored}/{operation.FilesRequested} action(s) succeeded."
            : $"{action} finished with errors: {operation.FilesRestored}/{operation.FilesRequested} action(s) succeeded. See Restore history for details.";
    }

    public static string Comparison(RestoreFolderComparisonResult comparison)
    {
        var changes = comparison.AddedCount + comparison.ModifiedCount + comparison.DeletedCount
            + comparison.RenamedCount + comparison.PermissionChangedCount;
        return changes == 0
            ? "Integrity comparison passed: live folder matches the selected baseline."
            : $"{changes} change(s) remain against the selected baseline. Review the remaining changes below.";
    }
}
