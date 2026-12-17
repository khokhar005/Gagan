using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class AuditAndEmailService : IAuditAndEmailService
{
    private readonly IAuditRepository _auditRepo;

    public AuditAndEmailService(IAuditRepository auditRepo)
    {
        _auditRepo = auditRepo;
    }

    public Task<List<EmailNotification>> GetSimulatedEmailsAsync(
        int? proposalId = null,
        CancellationToken cancellationToken = default)
    {
        return _auditRepo.GetEmailsAsync(proposalId, cancellationToken);
    }

    public Task<List<AuditLog>> GetAuditLogsAsync(
        int? proposalId = null,
        CancellationToken cancellationToken = default)
    {
        return _auditRepo.GetAuditLogsAsync(proposalId, cancellationToken);
    }

    public async Task LogAuditAsync(
        int? proposalId,
        string entityName,
        string actionType,
        string? oldValue,
        string? newValue,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            ProposalId = proposalId,
            EntityName = entityName,
            ActionType = actionType,
            OldValue = oldValue,
            NewValue = newValue,
            PerformedByType = actor.PerformedByType,
            PerformedById = actor.ActorId,
            PerformedByRole = actor.RoleKey,
            PerformedByName = actor.FullName,
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress,
            PerformedOn = DateTime.UtcNow
        };

        await _auditRepo.AddAuditLogAsync(log, cancellationToken).ConfigureAwait(false);
    }

    public Task<EmailNotification> QueueSimulatedEmailAsync(
        int? proposalId,
        string proposalRef,
        string toEmails,
        string? ccEmails,
        string subject,
        string bodyHtml,
        string triggeredByAction,
        CancellationToken cancellationToken = default)
    {
        var notification = new EmailNotification
        {
            ProposalId = proposalId,
            ProposalRef = proposalRef,
            ToEmails = toEmails,
            CcEmails = ccEmails,
            Subject = subject,
            BodyHtml = bodyHtml,
            TriggeredByAction = triggeredByAction,
            Status = EmailQueueStatus.SENT,
            RetryCount = 0,
            CreatedOn = DateTime.UtcNow,
            SentOn = DateTime.UtcNow
        };

        return _auditRepo.AddEmailAsync(notification, cancellationToken);
    }
}
