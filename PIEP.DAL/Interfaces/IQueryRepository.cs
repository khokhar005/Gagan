using PIEP.Models.Entities;

namespace PIEP.DAL.Interfaces;

public interface IQueryRepository
{
    Task<List<InfoRequestThread>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<InfoRequestThread>> GetByProposalIdAsync(int proposalId, CancellationToken cancellationToken = default);
    Task<InfoRequestThread?> GetByIdAsync(int threadId, CancellationToken cancellationToken = default);
    Task<InfoRequestThread> AddAsync(InfoRequestThread thread, CancellationToken cancellationToken = default);
    Task<InfoRequestThread> UpdateAsync(InfoRequestThread thread, CancellationToken cancellationToken = default);
    Task<int> GetOpenQueryCountAsync(CancellationToken cancellationToken = default);
}
