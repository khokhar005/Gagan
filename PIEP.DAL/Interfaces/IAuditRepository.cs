using PIEP.Models.Entities;

namespace PIEP.DAL.Interfaces;

public interface IAuditRepository
{
    Task<List<AuditLog>> GetAuditLogsAsync(int? proposalId = null, CancellationToken cancellationToken = default);
    Task<AuditLog> AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<List<EmailNotification>> GetEmailsAsync(int? proposalId = null, CancellationToken cancellationToken = default);
    Task<EmailNotification> AddEmailAsync(EmailNotification email, CancellationToken cancellationToken = default);
}
