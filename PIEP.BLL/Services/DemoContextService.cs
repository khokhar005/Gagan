using PIEP.BLL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class DemoContextService : IDemoContextService
{
    private static readonly IReadOnlyDictionary<DemoRole, DemoUserContext> RoleDirectory =
        new Dictionary<DemoRole, DemoUserContext>
        {
            [DemoRole.ED_Projects] = new()
            {
                Role = DemoRole.ED_Projects,
                ActorId = 1,
                RoleLabel = "ED (Projects)",
                FullName = "B S Arunachalam",
                Designation = "Executive Director (Projects)",
                UnitOrOrganization = "PFC Corporate Office - Projects Division",
                Email = "ed.projects@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-pfc-navy",
                ScopeSummary = "Oversight of Conventional & Renewable proposals, HOU assignment & Executive Portfolio Dashboard"
            },
            [DemoRole.ED_BDU] = new()
            {
                Role = DemoRole.ED_BDU,
                ActorId = 2,
                RoleLabel = "ED (EA)",
                FullName = "Ali Shah",
                Designation = "Executive Director (EA)",
                UnitOrOrganization = "PFC Corporate Office - BDU / New Tech",
                Email = "ed.bdu@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-pfc-navy",
                ScopeSummary = "New Tech (NEW_TECH_BDU) routing, HOU allocation & strategic corridor portfolio"
            },
            [DemoRole.HOU] = new()
            {
                Role = DemoRole.HOU,
                ActorId = 3,
                RoleLabel = "HOU (Head of Unit)",
                FullName = "B Praveen",
                Designation = "HoU",
                UnitOrOrganization = "PFC Appraisal & Project Unit",
                Email = "hou.projects@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-primary",
                ScopeSummary = "Unit-level officer assignment, Officer Handover/Transfer, and FASC pipeline supervision"
            },
            [DemoRole.EA_Officer] = new()
            {
                Role = DemoRole.EA_Officer,
                ActorId = 4,
                RoleLabel = "EA Officer",
                FullName = "Ilas Khairnar",
                Designation = "Senior Manager (Entity Appraisal)",
                UnitOrOrganization = "PFC Entity Appraisal (EA) Unit",
                Email = "ea.appraisal@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-info text-dark",
                ScopeSummary = "Dual-Unit EA Gate review, financial/credit queries, and Internal PFC chat"
            },
            [DemoRole.Project_Officer] = new()
            {
                Role = DemoRole.Project_Officer,
                ActorId = 5,
                RoleLabel = "Project Officer",
                FullName = "Gagandeep",
                Designation = "Deputy General Manager (Projects)",
                UnitOrOrganization = "PFC Project Appraisal & Monitoring Unit",
                Email = "proj.officer@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-info text-dark",
                ScopeSummary = "Dual-Unit Project Gate review, FASC/Monitoring queries, Document Vault & Borrower chat"
            },
            [DemoRole.Legal_Officer] = new()
            {
                Role = DemoRole.Legal_Officer,
                ActorId = 6,
                RoleLabel = "Legal Officer",
                FullName = "Sidharth Dahiya",
                Designation = "Manager (Legal & Documentation)",
                UnitOrOrganization = "PFC Legal Unit",
                Email = "legal.unit@pfcindia.com",
                IsPfcInternal = true,
                BadgeCssClass = "bg-secondary",
                ScopeSummary = "Loan Agreements, TRA/Escrow security perfection, Amendments Register & Legal Vault"
            },
            [DemoRole.BorrowerChecker] = new()
            {
                Role = DemoRole.BorrowerChecker,
                ActorId = 201,
                RoleLabel = "Borrower Checker (Auth Signatory)",
                FullName = "Vikramaditya Rathore",
                Designation = "Chief Financial Officer & Auth Signatory",
                UnitOrOrganization = "SuryaShakti Green Energy Pvt. Ltd. (SPV)",
                Email = "cfo@suryashaktigreen.in",
                IsPfcInternal = false,
                BadgeCssClass = "bg-success",
                ScopeSummary = "Sub-delegation management, digital e-Sign & formal submission of Maker-prepared query batches"
            },
            [DemoRole.BorrowerMaker] = new()
            {
                Role = DemoRole.BorrowerMaker,
                ActorId = 202,
                RoleLabel = "Borrower Maker",
                FullName = "Neha Kulkarni",
                Designation = "AVP - Structured Finance",
                UnitOrOrganization = "SuryaShakti Green Energy Pvt. Ltd. (SPV)",
                Email = "neha.kulkarni@suryashaktigreen.in",
                IsPfcInternal = false,
                BadgeCssClass = "bg-warning text-dark",
                ScopeSummary = "Loan application drafting, multi-file response batch preparation & Borrower-PFC chat"
            }
        };

    public DemoUserContext GetUserContext(DemoRole role)
    {
        return RoleDirectory.TryGetValue(role, out var ctx)
            ? ctx
            : RoleDirectory[DemoRole.ED_Projects];
    }

    public DemoUserContext GetUserContext(string? roleKey)
    {
        if (!string.IsNullOrWhiteSpace(roleKey) && Enum.TryParse<DemoRole>(roleKey, ignoreCase: true, out var parsed))
        {
            return GetUserContext(parsed);
        }

        return GetUserContext(DemoRole.ED_Projects);
    }

    public IReadOnlyList<DemoUserContext> GetAllDemoRoles()
    {
        return new[]
        {
            RoleDirectory[DemoRole.ED_Projects],
            RoleDirectory[DemoRole.ED_BDU],
            RoleDirectory[DemoRole.HOU],
            RoleDirectory[DemoRole.EA_Officer],
            RoleDirectory[DemoRole.Project_Officer],
            RoleDirectory[DemoRole.Legal_Officer],
            RoleDirectory[DemoRole.BorrowerChecker],
            RoleDirectory[DemoRole.BorrowerMaker]
        };
    }
}
