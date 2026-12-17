using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;

namespace PIEP.DAL.Repositories;

public class JsonAuditRepository : IAuditRepository
{
    private readonly JsonFileStore<AuditLog> _auditStore;
    private readonly JsonFileStore<EmailNotification> _emailStore;

    public JsonAuditRepository(JsonStorageOptions options)
    {
        _auditStore = new JsonFileStore<AuditLog>(options.GetFilePath("audit_logs.json"));
        _emailStore = new JsonFileStore<EmailNotification>(options.GetFilePath("emails.json"));
    }

    public async Task<List<AuditLog>> GetAuditLogsAsync(int? proposalId = null, CancellationToken cancellationToken = default)
    {
        var items = await _auditStore.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        var query = proposalId.HasValue
            ? items.Where(a => a.ProposalId == proposalId.Value)
            : items.AsEnumerable();

        return query.OrderByDescending(a => a.PerformedOn).ToList();
    }

    public Task<AuditLog> AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        return _auditStore.MutateAsync(items =>
        {
            auditLog.AuditId = items.Count == 0 ? 1 : items.Max(a => a.AuditId) + 1;
            if (auditLog.PerformedOn == default)
                auditLog.PerformedOn = DateTime.UtcNow;
            items.Add(auditLog);
            return auditLog;
        }, cancellationToken);
    }

    public async Task<List<EmailNotification>> GetEmailsAsync(int? proposalId = null, CancellationToken cancellationToken = default)
    {
        var items = await _emailStore.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        var query = proposalId.HasValue
            ? items.Where(e => e.ProposalId == proposalId.Value)
            : items.AsEnumerable();

        return query.OrderByDescending(e => e.CreatedOn).ToList();
    }

    public Task<EmailNotification> AddEmailAsync(EmailNotification email, CancellationToken cancellationToken = default)
    {
        return _emailStore.MutateAsync(items =>
        {
            email.EmailId = items.Count == 0 ? 1 : items.Max(e => e.EmailId) + 1;
            if (email.CreatedOn == default)
                email.CreatedOn = DateTime.UtcNow;
            if (email.SentOn == default)
                email.SentOn = DateTime.UtcNow;
            items.Add(email);
            return email;
        }, cancellationToken);
    }
}
