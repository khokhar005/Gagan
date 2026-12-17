using PIEP.Models.Enums;

namespace PIEP.Models.Entities;

/// <summary>
/// Maps 1:1 to PIEP_BORROWER_COMPANIES in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class BorrowerCompany
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CinNumber { get; set; } = string.Empty;
    public string PanNumber { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty; // PRIVATE SECTOR / STATE SECTOR / CENTRAL
    public string StateName { get; set; } = string.Empty;
    public string RegisteredAddress { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedOn { get; set; }
    public List<BorrowerUser> Delegates { get; set; } = new();
}

/// <summary>
/// Maps 1:1 to PIEP_BORROWER_USERS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class BorrowerUser
{
    public int UserId { get; set; }
    public int CompanyId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty; // Finance, Project, Corporate
    public string Designation { get; set; } = string.Empty;
    public string EmailId { get; set; } = string.Empty;
    public string ContactNo { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = "DEMO_POC_HASH";
    public BorrowerRoleType RoleType { get; set; } = BorrowerRoleType.MAKER;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps 1:1 to PIEP_PFC_OFFICERS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class PfcOfficer
{
    public int OfficerId { get; set; }
    public string EmpCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public OfficerUnit UnitName { get; set; }
    public OfficerDesignationRole DesignationRole { get; set; }
    public string EmailId { get; set; } = string.Empty;
    public string? ReportingEmpCode { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime LastSyncedOn { get; set; } = DateTime.UtcNow;
}
