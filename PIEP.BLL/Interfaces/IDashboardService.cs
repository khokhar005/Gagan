using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IDashboardService
{
    Task<DashboardViewModel> GetExecutiveDashboardAsync(
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default);

    Task<ProposalDetailViewModel?> GetProposalDetailAsync(
        int proposalId,
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mirrors PKG_PIEP_CORE.SP_GET_PROJECT_ONE_PAGER search by ProposalNo, LoanNo, or CompanyName.
    /// </summary>
    Task<ProjectOnePagerViewModel?> GetProjectOnePagerAsync(
        string searchTerm,
        CancellationToken cancellationToken = default);

    Task<CentralOnePagerPageViewModel> GetCentralOnePagerPageAsync(
        string? searchTerm,
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default);

    Task<HandoverConsoleViewModel> GetHandoverConsoleAsync(
        DemoUserContext currentUser,
        CancellationToken cancellationToken = default);
}
