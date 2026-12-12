using IntegrityGuard.Application.Models;
namespace IntegrityGuard.Application.Interfaces;

public interface IEmailSettingsStore
{
    EmailNotificationSettings Load();
    void Save(EmailNotificationSettings settings);
}
public interface IEmailNotificationSender
{
    Task SendAsync(EmailNotificationSettings settings, string subject, string body, CancellationToken cancellationToken = default);
}
public interface IJobEmailNotificationService
{
    Task NotifyAsync(AgentJob job, AgentJobState result, CancellationToken cancellationToken = default);
    Task SendTestAsync(CancellationToken cancellationToken = default);
}
