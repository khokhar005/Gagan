using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Repositories;

public class JsonQueryRepository : IQueryRepository
{
    private readonly JsonFileStore<InfoRequestThread> _store;

    public JsonQueryRepository(JsonStorageOptions options)
    {
        _store = new JsonFileStore<InfoRequestThread>(options.GetFilePath("queries.json"));
    }

    public async Task<List<InfoRequestThread>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.OrderByDescending(q => q.CreatedOn).ToList();
    }

    public async Task<List<InfoRequestThread>> GetByProposalIdAsync(int proposalId, CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items
            .Where(q => q.ProposalId == proposalId)
            .OrderByDescending(q => q.CreatedOn)
            .ToList();
    }

    public async Task<InfoRequestThread?> GetByIdAsync(int threadId, CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.FirstOrDefault(q => q.ThreadId == threadId);
    }

    public Task<InfoRequestThread> AddAsync(InfoRequestThread thread, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            thread.ThreadId = items.Count == 0 ? 1 : items.Max(q => q.ThreadId) + 1;
            thread.CreatedOn = DateTime.UtcNow;
            items.Add(thread);
            return thread;
        }, cancellationToken);
    }

    public Task<InfoRequestThread> UpdateAsync(InfoRequestThread thread, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var idx = items.FindIndex(q => q.ThreadId == thread.ThreadId);
            if (idx < 0)
                throw new KeyNotFoundException($"Query thread #{thread.ThreadId} was not found.");

            items[idx] = thread;
            return thread;
        }, cancellationToken);
    }

    public async Task<int> GetOpenQueryCountAsync(CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.Count(q => q.ThreadStatus != ThreadStatus.ACCEPTED_LOGGED);
    }
}
