using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;

namespace PIEP.DAL.Repositories;

public class JsonProposalRepository : IProposalRepository
{
    private readonly JsonFileStore<LoanProposal> _store;

    public JsonProposalRepository(JsonStorageOptions options)
    {
        _store = new JsonFileStore<LoanProposal>(options.GetFilePath("proposals.json"));
    }

    public async Task<List<LoanProposal>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return list.OrderByDescending(p => p.ReceiptDate).ToList();
    }

    public async Task<LoanProposal?> GetByIdAsync(int proposalId, CancellationToken cancellationToken = default)
    {
        var list = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return list.FirstOrDefault(p => p.ProposalId == proposalId);
    }

    public async Task<LoanProposal?> GetByProposalNoAsync(string proposalNo, CancellationToken cancellationToken = default)
    {
        var list = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return list.FirstOrDefault(p =>
            !string.IsNullOrWhiteSpace(p.ProposalNo) &&
            p.ProposalNo.Equals(proposalNo, StringComparison.OrdinalIgnoreCase));
    }

    public Task<LoanProposal> AddAsync(LoanProposal proposal, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            proposal.ProposalId = items.Count == 0 ? 1 : items.Max(p => p.ProposalId) + 1;
            proposal.CreatedOn = DateTime.UtcNow;
            proposal.ModifiedOn = DateTime.UtcNow;
            items.Add(proposal);
            return proposal;
        }, cancellationToken);
    }

    public Task<LoanProposal> UpdateAsync(LoanProposal proposal, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var idx = items.FindIndex(p => p.ProposalId == proposal.ProposalId);
            if (idx < 0)
                throw new KeyNotFoundException($"Proposal #{proposal.ProposalId} was not found.");

            proposal.ModifiedOn = DateTime.UtcNow;
            items[idx] = proposal;
            return proposal;
        }, cancellationToken);
    }

    /// <summary>
    /// Mirrors SEQ_PIEP_PROPOSAL_NO (START WITH 10001) + 'P/' || LPAD(NEXTVAL, 6, '0') -> e.g., P/010001.
    /// </summary>
    public async Task<string> GenerateNextProposalNoAsync(CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        var maxSeq = 10000;
        foreach (var p in items)
        {
            if (!string.IsNullOrWhiteSpace(p.ProposalNo) &&
                p.ProposalNo.StartsWith("P/", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(p.ProposalNo[2..], out var parsed) &&
                parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        return $"P/{maxSeq + 1:D6}";
    }
}
