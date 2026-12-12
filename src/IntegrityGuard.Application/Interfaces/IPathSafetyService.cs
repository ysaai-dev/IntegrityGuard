namespace IntegrityGuard.Application.Interfaces;

public interface IPathSafetyService
{
    string NormalizeRelativePath(string relativePath);
    bool IsPathUnderRoot(string rootPath, string candidatePath);
    string GetSafeFullPath(string rootPath, string relativePath);
    void EnsureSafeDestination(string rootPath, string relativePath);
    bool IsApplicationDataPath(string path, string applicationDataRoot);
}
