using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Repositories;

public class JsonDocumentRepository : IDocumentRepository
{
    private readonly JsonFileStore<ProjectDocument> _store;

    public JsonDocumentRepository(JsonStorageOptions options)
    {
        _store = new JsonFileStore<ProjectDocument>(options.GetFilePath("documents.json"));
    }

    public async Task<List<ProjectDocument>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.Where(d => !d.IsDeleted).OrderByDescending(d => d.UploadedOn).ToList();
    }

    public async Task<List<ProjectDocument>> GetByProposalIdAsync(
        int proposalId,
        DocCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        var query = items.Where(d => !d.IsDeleted && d.ProposalId == proposalId);
        if (category.HasValue)
        {
            query = query.Where(d => d.DocCategory == category.Value);
        }

        return query.OrderByDescending(d => d.UploadedOn).ToList();
    }

    public async Task<ProjectDocument?> GetByIdAsync(int docId, CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.FirstOrDefault(d => d.DocId == docId && !d.IsDeleted);
    }

    public Task<ProjectDocument> AddAsync(ProjectDocument document, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            document.DocId = items.Count == 0 ? 1 : items.Max(d => d.DocId) + 1;
            if (document.UploadedOn == default)
                document.UploadedOn = DateTime.UtcNow;
            items.Add(document);
            return document;
        }, cancellationToken);
    }

    public Task<bool> SoftDeleteAsync(int docId, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var doc = items.FirstOrDefault(d => d.DocId == docId);
            if (doc is null) return false;
            doc.IsDeleted = true;
            return true;
        }, cancellationToken);
    }
}
