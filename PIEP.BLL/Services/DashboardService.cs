using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class DashboardService : IDashboardService
{
    private readonly IProposalRepository _proposalRepo;
    private readonly IQueryRepository _queryRepo;
    private readonly IDocumentRepository _documentRepo;
    private readonly IChatRepository _chatRepo;
    private readonly IAuditRepository _auditRepo;
    private readonly IBorrowerRepository _borrowerRepo;

    public DashboardService(
        IProposalRepository proposalRepo,
        IQueryRepository queryRepo,
        IDocumentRepository documentRepo,
        IChatRepository chatRepo,
        IAuditRepository auditRepo,
        IBorrowerRepository borrowerRepo)
    {
        _proposalRepo = proposalRepo;
        _queryRepo = queryRepo;
        _documentRepo = documentRepo;
        _chatRepo = chatRepo;
        _auditRepo = auditRepo;
        _borrowerRepo = borrowerRepo;
    }

    public async Task<DashboardViewModel> GetExecutiveDashboardAsync(
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        var proposals = await _proposalRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var queries = await _queryRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var docs = await _documentRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var chats = await _chatRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var emails = await _auditRepo.GetEmailsAsync(null, cancellationToken).ConfigureAwait(false);

        var rows = new List<ProposalListItemViewModel>(proposals.Count);

        foreach (var p in proposals)
        {
            var eaStatus = p.UnitReviews
                .FirstOrDefault(r => r.UnitType == ReviewUnitType.EA_UNIT)?.ReviewStatus
                ?? ReviewStatus.PENDING;

            var projStatus = p.UnitReviews
                .FirstOrDefault(r => r.UnitType == ReviewUnitType.PROJECT_UNIT)?.ReviewStatus
                ?? ReviewStatus.PENDING;

            var isPendingDual =
                string.IsNullOrWhiteSpace(p.ProposalNo) &&
                p.CurrentStage != ProposalStage.REJECTED &&
                p.CurrentStage != ProposalStage.CLOSED &&
                (eaStatus != ReviewStatus.ACCEPTED || projStatus != ReviewStatus.ACCEPTED);

            var propQueries = queries.Where(q => q.ProposalId == p.ProposalId).ToList();
            var openQueries = propQueries.Count(q => q.ThreadStatus != ThreadStatus.ACCEPTED_LOGGED);
            var propDocs = docs.Count(d => d.ProposalId == p.ProposalId);
            var propChats = chats.Count(c =>
                c.ProposalId == p.ProposalId &&
                (currentUser.IsPfcInternal || c.ChannelType == ChatChannelType.BORROWER_PFC));

            var primaryOfficer = p.OfficerAssignments
                .FirstOrDefault(a => a.IsCurrentOwner && a.AssignedRole == AssignedOfficerRole.PROJECT_OFFICER)
                ?? p.OfficerAssignments.FirstOrDefault(a => a.IsCurrentOwner);

            rows.Add(new ProposalListItemViewModel
            {
                ProposalId = p.ProposalId,
                ProposalNo = p.ProposalNo,
                LoanNo = p.LoanNo,
                ProjectName = p.ProjectName,
                CompanyName = p.CompanyName,
                Sector = p.Sector,
                StateName = p.StateName,
                TechnologyType = p.TechnologyType,
                SchemeType = p.SchemeType,
                ProposalCostCr = p.ProposalCostCr,
                AmountSoughtCr = p.AmountSoughtCr,
                SanctionedLoanCr = p.FinancialSummary?.SanctionedLoanCr ?? 0m,
                DisbursedAmtCr = p.FinancialSummary?.DisbursedAmtCr ?? 0m,
                IsOnlineFasc = p.IsOnlineFasc,
                CurrentStage = p.CurrentStage,
                EaReviewStatus = eaStatus,
                ProjectReviewStatus = projStatus,
                IsPendingDualApproval = isPendingDual,
                OpenQueryCount = openQueries,
                TotalQueryCount = propQueries.Count,
                DocumentCount = propDocs,
                ChatMessageCount = propChats,
                AssignedOfficerName = primaryOfficer?.OfficerName ?? "Unassigned",
                ReceiptDate = p.ReceiptDate
            });
        }

        return new DashboardViewModel
        {
            CurrentUser = currentUser,
            TotalProposals = rows.Count,
            PendingDualApproval = rows.Count(r => r.IsPendingDualApproval),
            OpenQueries = queries.Count(q => q.ThreadStatus != ThreadStatus.ACCEPTED_LOGGED),
            SanctionedPortfolioCr = rows.Sum(r => r.SanctionedLoanCr),
            TotalAmountSoughtCr = rows.Sum(r => r.AmountSoughtCr),
            TotalDisbursedCr = rows.Sum(r => r.DisbursedAmtCr),
            OnlineFascCount = rows.Count(r => r.IsOnlineFasc),
            ActiveMonitoringCount = rows.Count(r => r.CurrentStage == ProposalStage.ACTIVE_MONITORING),
            SimulatedEmailCount = emails.Count,
            Proposals = rows,
            AvailableStages = rows.Select(r => r.CurrentStage.ToString()).Distinct().OrderBy(s => s).ToList(),
            AvailableTechnologies = rows.Select(r => r.TechnologyType.ToString()).Distinct().OrderBy(s => s).ToList(),
            AvailableSectors = rows.Select(r => r.Sector).Distinct().OrderBy(s => s).ToList()
        };
    }

    public async Task<ProposalDetailViewModel?> GetProposalDetailAsync(
        int proposalId,
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        var proposal = await _proposalRepo.GetByIdAsync(proposalId, cancellationToken).ConfigureAwait(false);
        if (proposal is null) return null;

        var company = await _borrowerRepo.GetCompanyByIdAsync(proposal.CompanyId, cancellationToken).ConfigureAwait(false);
        var allOfficers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var queries = await _queryRepo.GetByProposalIdAsync(proposalId, cancellationToken).ConfigureAwait(false);
        var docs = await _documentRepo.GetByProposalIdAsync(proposalId, null, cancellationToken).ConfigureAwait(false);
        var chats = await _chatRepo.GetByProposalIdAsync(
            proposalId,
            currentUser.IsPfcInternal ? null : ChatChannelType.BORROWER_PFC,
            cancellationToken).ConfigureAwait(false);
        var audits = await _auditRepo.GetAuditLogsAsync(proposalId, cancellationToken).ConfigureAwait(false);

        return new ProposalDetailViewModel
        {
            Proposal = proposal,
            Company = company,
            AllOfficers = allOfficers,
            Queries = queries,
            Documents = docs,
            ChatMessages = chats,
            AuditLogs = audits,
            CurrentUser = currentUser
        };
    }

    public async Task<ProjectOnePagerViewModel?> GetProjectOnePagerAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm)) return null;

        var term = searchTerm.Trim();
        var proposals = await _proposalRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var match = proposals.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(p.ProposalNo) && p.ProposalNo.Equals(term, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(p.LoanNo) && p.LoanNo.Equals(term, StringComparison.OrdinalIgnoreCase)) ||
            p.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            p.ProjectName.Contains(term, StringComparison.OrdinalIgnoreCase));

        if (match is null) return null;

        var docs = await _documentRepo.GetByProposalIdAsync(match.ProposalId, null, cancellationToken).ConfigureAwait(false);

        return new ProjectOnePagerViewModel
        {
            Proposal = match,
            CurrentOfficers = match.OfficerAssignments.Where(a => a.IsCurrentOwner).ToList(),
            ActiveDocuments = docs
        };
    }

    public async Task<CentralOnePagerPageViewModel> GetCentralOnePagerPageAsync(
        string? searchTerm,
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        var allProposals = await _proposalRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var allOfficers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);
        var officerMap = allOfficers.ToDictionary(o => o.OfficerId);

        var vm = new CentralOnePagerPageViewModel
        {
            SearchTerm = searchTerm?.Trim(),
            SearchExecuted = !string.IsNullOrWhiteSpace(searchTerm),
            AllProposalsIndex = allProposals,
            CurrentUser = currentUser
        };

        // Match SP_GET_PROJECT_ONE_PAGER lookup (or default to first sanctioned proposal if none searched yet)
        LoanProposal? match = null;
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            match = allProposals.FirstOrDefault(p =>
                (!string.IsNullOrWhiteSpace(p.ProposalNo) && p.ProposalNo.Equals(term, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(p.LoanNo) && p.LoanNo.Equals(term, StringComparison.OrdinalIgnoreCase)) ||
                p.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.ProjectName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            match = allProposals.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.LoanNo)) ?? allProposals.FirstOrDefault();
        }

        if (match is not null)
        {
            vm.Proposal = match;
            vm.ActiveDocuments = await _documentRepo.GetByProposalIdAsync(match.ProposalId, null, cancellationToken).ConfigureAwait(false);
            vm.CurrentOfficers = match.OfficerAssignments
                .Where(a => a.IsCurrentOwner)
                .Select(a =>
                {
                    officerMap.TryGetValue(a.OfficerId, out var off);
                    return new OnePagerOfficerItem
                    {
                        AssignedRole = a.AssignedRole,
                        EmpCode = off?.EmpCode ?? $"EMP{a.OfficerId:D3}",
                        FullName = off?.FullName ?? a.OfficerName,
                        UnitName = off?.UnitName ?? OfficerUnit.PROJECT,
                        EmailId = off?.EmailId ?? "officer@pfcindia.com",
                        AssignedOn = a.AssignedOn
                    };
                })
                .ToList();
        }

        return vm;
    }

    public async Task<HandoverConsoleViewModel> GetHandoverConsoleAsync(
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default)
    {
        var proposals = await _proposalRepo.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var officers = await _borrowerRepo.GetAllOfficersAsync(cancellationToken).ConfigureAwait(false);

        return new HandoverConsoleViewModel
        {
            Proposals = proposals,
            AllOfficers = officers,
            CurrentUser = currentUser
        };
    }
}
