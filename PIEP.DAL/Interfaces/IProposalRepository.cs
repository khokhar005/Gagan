using PIEP.Models.Entities;

namespace PIEP.DAL.Interfaces;

public interface IProposalRepository
{
    Task<List<LoanProposal>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LoanProposal?> GetByIdAsync(int proposalId, CancellationToken cancellationToken = default);
    Task<LoanProposal?> GetByProposalNoAsync(string proposalNo, CancellationToken cancellationToken = default);
    Task<LoanProposal> AddAsync(LoanProposal proposal, CancellationToken cancellationToken = default);
    Task<LoanProposal> UpdateAsync(LoanProposal proposal, CancellationToken cancellationToken = default);
    Task<string> GenerateNextProposalNoAsync(CancellationToken cancellationToken = default);
}
