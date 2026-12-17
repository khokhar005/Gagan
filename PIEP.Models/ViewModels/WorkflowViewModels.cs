using System.ComponentModel.DataAnnotations;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.Models.ViewModels;

public class OnboardingViewModel
{
    public List<BorrowerCompany> Companies { get; set; } = new();
    public BorrowerCompany? SelectedCompany { get; set; }
    public DemoUserContext CurrentUser { get; set; } = new();
}

public class SaveCompanyRequest
{
    public int CompanyId { get; set; }

    [Required, StringLength(250)]
    public string CompanyName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string CinNumber { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string PanNumber { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Sector { get; set; } = "PRIVATE SECTOR";

    [Required, StringLength(100)]
    public string StateName { get; set; } = string.Empty;

    [StringLength(500)]
    public string RegisteredAddress { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class SaveBorrowerUserRequest
{
    public int UserId { get; set; }
    public int CompanyId { get; set; }

    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Department { get; set; } = "Finance";

    [Required, StringLength(100)]
    public string Designation { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string EmailId { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string ContactNo { get; set; } = string.Empty;

    [Required]
    public BorrowerRoleType RoleType { get; set; } = BorrowerRoleType.MAKER;
}

public class ToggleBorrowerUserRequest
{
    public int CompanyId { get; set; }
    public int UserId { get; set; }
    public bool IsActive { get; set; }
}

public class CreateLoanProposalViewModel
{
    public List<BorrowerCompany> Companies { get; set; } = new();
    public DemoUserContext CurrentUser { get; set; } = new();

    // Core PIEP_LOAN_PROPOSALS & PAMS Proposal Details fields
    [Required]
    public int CompanyId { get; set; }

    [Required]
    public DateTime ProposalDate { get; set; } = DateTime.Today;

    [Required, StringLength(400)]
    public string ProjectName { get; set; } = string.Empty; // Description

    [StringLength(100)]
    public string? SectorOverride { get; set; }

    [StringLength(100)]
    public string? StateOverride { get; set; }

    [Required]
    public TechnologyType TechnologyType { get; set; } = TechnologyType.CONVENTIONAL;

    [Required, StringLength(100)]
    public string MainType { get; set; } = "Generation";

    [StringLength(100)]
    public string SubType { get; set; } = "Thermal";

    [StringLength(100)]
    public string SubSubType { get; set; } = string.Empty;

    [Range(0.01, 500000)]
    public decimal ProposalCostCr { get; set; }

    [Range(1, 100)]
    public decimal MaxPermissibleLoanPct { get; set; } = 70m;

    public decimal MaxPermissibleAmountCr { get; set; }

    [Range(0.01, 500000)]
    public decimal AmountSoughtCr { get; set; }

    [Required, StringLength(150)]
    public string SchemeType { get; set; } = "Generation - Thermal"; // Proposal Type / Scheme

    [Required, StringLength(150)]
    public string SchemeCategory { get; set; } = "Regular Financing"; // Scheme Category

    [StringLength(150)]
    public string SubSchemeType { get; set; } = string.Empty;

    public bool ProjectFinancing { get; set; } = true;
    public bool SiteVisitRequired { get; set; } = false;
    public decimal? CapacityMw { get; set; }

    [StringLength(200)]
    public string? MapProject { get; set; }

    [Required, StringLength(60)]
    public string LoanType { get; set; } = "Normal";

    [StringLength(200)]
    public string? Location { get; set; }

    [Required, StringLength(150)]
    public string SanctionDepartment { get; set; } = "Projects - Thermal & Hydro";

    [Required, StringLength(150)]
    public string DisbursementDepartment { get; set; } = "Disbursement & Monitoring Unit";

    [Required, StringLength(100)]
    public string ErpSchemeCode { get; set; } = "ERP-PFC-GEN-01";

    [StringLength(150)]
    public string? LetterNo { get; set; }

    public DateTime? CompleteInfoReceiptDate { get; set; }

    [Required, StringLength(60)]
    public string ProposalNature { get; set; } = "New";

    [StringLength(60)]
    public string? ExistingMasterLoanNo { get; set; }

    [Required]
    public DateTime ReceiptDate { get; set; } = DateTime.Today;

    [Required, StringLength(30)]
    public string OrganizationId { get; set; } = "PFC";

    public DateTime? IssueToAppraisalOfficerDate { get; set; }
    public DateTime? ReceiptByHouDate { get; set; }

    [StringLength(2000)]
    public string? Remarks { get; set; }

    public List<AmountSoughtItem> AmountSoughtDetails { get; set; } = new()
    {
        new AmountSoughtItem
        {
            ProductCode = "TL-INR",
            ProductName = "Rupee Term Loan",
            EntryType = "Fresh",
            Currency = "INR",
            ExchangeRate = 1.00m
        }
    };
}

public class AssignOfficerRequest
{
    public int ProposalId { get; set; }
    public int OfficerId { get; set; }
    public AssignedOfficerRole AssignedRole { get; set; }
    public string? HandoverRemarks { get; set; }
}

public class SubmitUnitReviewRequest
{
    public int ProposalId { get; set; }
    public ReviewUnitType UnitType { get; set; }
    public ReviewStatus ReviewStatus { get; set; }

    [Required, StringLength(2000)]
    public string Remarks { get; set; } = string.Empty;
}

public class AdvanceStageRequest
{
    public int ProposalId { get; set; }
    public ProposalStage TargetStage { get; set; }
    public string? Remarks { get; set; }
}

public class RaiseQueryRequest
{
    public int ProposalId { get; set; }
    public QueryStage StageName { get; set; } = QueryStage.FASC_SCREENING;
    public QueryRequestType RequestType { get; set; } = QueryRequestType.NEW_INFO;

    [Required, StringLength(300)]
    public string SubjectLine { get; set; } = string.Empty;

    [Required]
    public string QueryText { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Remarks { get; set; }

    public DateTime? DueDate { get; set; }
}

public class MakerDraftBatchRequest
{
    public int ProposalId { get; set; }
    public int ThreadId { get; set; }
    public int? BatchId { get; set; }

    [Required]
    public string ResponseRemarks { get; set; } = string.Empty;

    public bool IsPhysicalSub { get; set; }
    public bool SendToChecker { get; set; } = true;
}

public class CheckerSignBatchRequest
{
    public int ProposalId { get; set; }
    public int ThreadId { get; set; }
    public int BatchId { get; set; }
    public string? CheckerRemarks { get; set; }
}

public class OfficerReviewBatchRequest
{
    public int ProposalId { get; set; }
    public int ThreadId { get; set; }
    public int BatchId { get; set; }
    public bool AcceptAndLog { get; set; }

    [Required, StringLength(2000)]
    public string OfficerRemarks { get; set; } = string.Empty;
}

public class UploadedFilePayload
{
    public string OriginalFileName { get; set; } = string.Empty;
    public string StorageRelPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Sha256Checksum { get; set; } = string.Empty;
    public DocCategory DocCategory { get; set; } = DocCategory.OTHER;
    public string? PeriodOrRef { get; set; }
    public string? Remarks { get; set; }
}
