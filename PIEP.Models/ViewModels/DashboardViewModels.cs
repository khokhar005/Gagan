using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.Models.ViewModels;

public class DemoUserContext
{
    public DemoRole Role { get; set; }
    public int ActorId { get; set; } // OfficerId (1..6) for PFC officers, UserId (201/202) for Borrower roles
    public string RoleKey => Role.ToString();
    public string RoleLabel { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string UnitOrOrganization { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsPfcInternal { get; set; }
    public string PerformedByType => IsPfcInternal ? "PFC_OFFICER" : "BORROWER";
    public string PortalGroup => IsPfcInternal ? "PFC Internal Officer" : "Borrower Portal";
    public string BadgeCssClass { get; set; } = "bg-primary";
    public string ScopeSummary { get; set; } = string.Empty;
}

public class DashboardViewModel
{
    public DemoUserContext CurrentUser { get; set; } = new();

    // Primary KPI Cards
    public int TotalProposals { get; set; }
    public int PendingDualApproval { get; set; }
    public int OpenQueries { get; set; }
    public decimal SanctionedPortfolioCr { get; set; }

    // Supporting Operational Metrics
    public decimal TotalAmountSoughtCr { get; set; }
    public decimal TotalDisbursedCr { get; set; }
    public int OnlineFascCount { get; set; }
    public int ActiveMonitoringCount { get; set; }
    public int SimulatedEmailCount { get; set; }

    public List<ProposalListItemViewModel> Proposals { get; set; } = new();
    public List<string> AvailableStages { get; set; } = new();
    public List<string> AvailableTechnologies { get; set; } = new();
    public List<string> AvailableSectors { get; set; } = new();
}

public class ProposalListItemViewModel
{
    public int ProposalId { get; set; }
    public string? ProposalNo { get; set; }
    public string? LoanNo { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string StateName { get; set; } = string.Empty;
    public TechnologyType TechnologyType { get; set; }
    public string SchemeType { get; set; } = string.Empty;
    public decimal ProposalCostCr { get; set; }
    public decimal AmountSoughtCr { get; set; }
    public decimal SanctionedLoanCr { get; set; }
    public decimal DisbursedAmtCr { get; set; }
    public bool IsOnlineFasc { get; set; }
    public ProposalStage CurrentStage { get; set; }
    public ReviewStatus EaReviewStatus { get; set; } = ReviewStatus.PENDING;
    public ReviewStatus ProjectReviewStatus { get; set; } = ReviewStatus.PENDING;
    public bool IsPendingDualApproval { get; set; }
    public int OpenQueryCount { get; set; }
    public int TotalQueryCount { get; set; }
    public int DocumentCount { get; set; }
    public int ChatMessageCount { get; set; }
    public string AssignedOfficerName { get; set; } = "Unassigned";
    public DateTime ReceiptDate { get; set; }
}

public class ProposalDetailViewModel
{
    public LoanProposal Proposal { get; set; } = new();
    public BorrowerCompany? Company { get; set; }
    public List<PfcOfficer> AllOfficers { get; set; } = new();
    public List<InfoRequestThread> Queries { get; set; } = new();
    public List<ProjectDocument> Documents { get; set; } = new();
    public List<ChatMessage> ChatMessages { get; set; } = new();
    public List<AuditLog> AuditLogs { get; set; } = new();
    public DemoUserContext CurrentUser { get; set; } = new();
}

/// <summary>
/// Matches the 3-cursor output of PKG_PIEP_CORE.SP_GET_PROJECT_ONE_PAGER.
/// </summary>
public class ProjectOnePagerViewModel
{
    public LoanProposal Proposal { get; set; } = new();
    public List<OfficerAssignment> CurrentOfficers { get; set; } = new();
    public List<ProjectDocument> ActiveDocuments { get; set; } = new();
}
