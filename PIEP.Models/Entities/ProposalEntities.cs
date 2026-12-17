using PIEP.Models.Enums;

namespace PIEP.Models.Entities;

/// <summary>
/// Maps 1:1 to PIEP_LOAN_PROPOSALS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class LoanProposal
{
    public int ProposalId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty; // Denormalized display field
    public string Sector { get; set; } = string.Empty;
    public string StateName { get; set; } = string.Empty;
    public string? ProposalNo { get; set; } // Generated ONLY post Dual-Unit Approval (e.g., P/010001)
    public string? LoanNo { get; set; }     // Populated post Sanction Letter
    public string ProjectName { get; set; } = string.Empty;
    public TechnologyType TechnologyType { get; set; }
    public string SchemeType { get; set; } = string.Empty;
    public string SubSchemeType { get; set; } = string.Empty;
    public decimal ProposalCostCr { get; set; }
    public decimal AmountSoughtCr { get; set; }
    public bool IsOnlineFasc { get; set; }
    public ProposalStage CurrentStage { get; set; } = ProposalStage.SUBMITTED;
    public string IpfsSyncStatus { get; set; } = "PENDING";
    public DateTime ReceiptDate { get; set; } = DateTime.UtcNow;
    public int? SubmittedByUserId { get; set; }
    public string SubmittedByName { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedOn { get; set; }

    // Standard PFC PAMS Proposal Details attributes (PRPSLDTL_FEE_NEW1)
    public DateTime ProposalDate { get; set; } = DateTime.UtcNow;
    public string MainType { get; set; } = string.Empty;
    public string SubType { get; set; } = string.Empty;
    public string SubSubType { get; set; } = string.Empty;
    public decimal MaxPermissibleLoanPct { get; set; } = 70m;
    public decimal MaxPermissibleAmountCr { get; set; }
    public string SchemeCategory { get; set; } = string.Empty;
    public bool ProjectFinancing { get; set; } = true;
    public bool SiteVisitRequired { get; set; }
    public decimal? CapacityMw { get; set; }
    public string? MapProject { get; set; }
    public string LoanType { get; set; } = "Normal";
    public string? Location { get; set; }
    public string? SanctionDepartment { get; set; }
    public string? DisbursementDepartment { get; set; }
    public string? ErpSchemeCode { get; set; }
    public string? LetterNo { get; set; }
    public DateTime? CompleteInfoReceiptDate { get; set; }
    public string ProposalNature { get; set; } = "New";
    public string? ExistingMasterLoanNo { get; set; }
    public string OrganizationId { get; set; } = "PFC";
    public DateTime? IssueToAppraisalOfficerDate { get; set; }
    public DateTime? ReceiptByHouDate { get; set; }
    public string? Remarks { get; set; }
    public List<AmountSoughtItem> AmountSoughtDetails { get; set; } = new();

    public List<ProposalUnitReview> UnitReviews { get; set; } = new();
    public List<OfficerAssignment> OfficerAssignments { get; set; } = new();
    public LoanFinancialSummary? FinancialSummary { get; set; }
    public List<AmendmentRecord> Amendments { get; set; } = new();
}

/// <summary>
/// PAMS Amount Sought Details row (Product Master breakdown).
/// </summary>
public class AmountSoughtItem
{
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string EntryType { get; set; } = "Fresh";
    public string Currency { get; set; } = "INR";
    public decimal AmountSoughtInCurrency { get; set; }
    public decimal ExchangeRate { get; set; } = 1.00m;
    public decimal AmountInrCr { get; set; }
}

/// <summary>
/// Maps 1:1 to PIEP_PROPOSAL_UNIT_REVIEWS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class ProposalUnitReview
{
    public int ReviewId { get; set; }
    public int ProposalId { get; set; }
    public ReviewUnitType UnitType { get; set; }
    public int ReviewedByOfficer { get; set; }
    public string ReviewedByName { get; set; } = string.Empty;
    public ReviewStatus ReviewStatus { get; set; } = ReviewStatus.PENDING;
    public string Remarks { get; set; } = string.Empty;
    public DateTime ActionDate { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps 1:1 to PIEP_OFFICER_ASSIGNMENTS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class OfficerAssignment
{
    public int AssignmentId { get; set; }
    public int ProposalId { get; set; }
    public int OfficerId { get; set; }
    public string OfficerName { get; set; } = string.Empty;
    public AssignedOfficerRole AssignedRole { get; set; }
    public bool IsCurrentOwner { get; set; } = true;
    public int? AssignedBy { get; set; }
    public string AssignedByName { get; set; } = "SYSTEM";
    public DateTime AssignedOn { get; set; } = DateTime.UtcNow;
    public DateTime? TransferredOn { get; set; }
    public string? HandoverRemarks { get; set; }
}

/// <summary>
/// Maps 1:1 to PIEP_LOAN_FINANCIAL_SUMMARY in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class LoanFinancialSummary
{
    public int SummaryId { get; set; }
    public int ProposalId { get; set; }
    public decimal ProjectCostCr { get; set; }
    public string DebtEquityRatio { get; set; } = "70:30";
    public decimal SanctionedLoanCr { get; set; }
    public decimal DisbursedAmtCr { get; set; }
    public decimal OutstandingAmtCr { get; set; }
    public DateTime? CodDate { get; set; }
    public string RepaymentStatus { get; set; } = string.Empty;
    public string SecurityStatus { get; set; } = string.Empty;
    public string KeyHighlightNotes { get; set; } = string.Empty;
    public DateTime LastUpdatedOn { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps 1:1 to PIEP_AMENDMENT_RECORDS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class AmendmentRecord
{
    public int AmendmentId { get; set; }
    public int ProposalId { get; set; }
    public DateTime AmendmentDate { get; set; }
    public string Particulars { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public int? DocId { get; set; }
    public int CreatedByOfficer { get; set; }
    public string CreatedByOfficerName { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
