namespace IntegrityGuard.Application.Interfaces;

public interface IDependencyCheckNvdApiKeyProvider
{
    string? ResolveApiKey();

    bool IsConfigured();
}
