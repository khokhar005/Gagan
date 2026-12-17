using PIEP.Models.Entities;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IAuditAndEmailService
{
    Task<List<EmailNotification>> GetSimulatedEmailsAsync(int? proposalId = null, CancellationToken cancellationToken = default);
    Task<List<AuditLog>> GetAuditLogsAsync(int? proposalId = null, CancellationToken cancellationToken = default);

    Task LogAuditAsync(
        int? proposalId,
        string entityName,
        string actionType,
        string? oldValue,
        string? newValue,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<EmailNotification> QueueSimulatedEmailAsync(
        int? proposalId,
        string proposalRef,
        string toEmails,
        string? ccEmails,
        string subject,
        string bodyHtml,
        string triggeredByAction,
        CancellationToken cancellationToken = default);
}
