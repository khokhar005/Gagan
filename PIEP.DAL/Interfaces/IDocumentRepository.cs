using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Interfaces;

public interface IDocumentRepository
{
    Task<List<ProjectDocument>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<ProjectDocument>> GetByProposalIdAsync(
        int proposalId,
        DocCategory? category = null,
        CancellationToken cancellationToken = default);
    Task<ProjectDocument?> GetByIdAsync(int docId, CancellationToken cancellationToken = default);
    Task<ProjectDocument> AddAsync(ProjectDocument document, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(int docId, CancellationToken cancellationToken = default);
}
