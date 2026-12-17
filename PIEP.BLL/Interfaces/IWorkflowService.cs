using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

/// <summary>
/// C# business-logic implementation of PKG_PIEP_CORE (02_PKG_PIEP_CORE.sql).
/// </summary>
public interface IWorkflowService
{
    (ProposalStage InitialStage, bool IsOnlineFasc, OfficerUnit TargetEdUnit) DetermineTechAutoRouting(TechnologyType techType);

    /// <summary>
    /// Mirrors SP_CREATE_LOAN_PROPOSAL: sets IS_ONLINE_FASC, routes NEW_TECH_BDU -> BDU ED (else PROJECT ED),
    /// auto-assigns active ED, initializes financial summary, writes audit log, and triggers simulated email.
    /// </summary>
    Task<(LoanProposal Proposal, string Status)> CreateLoanProposalAsync(
        CreateLoanProposalViewModel request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers uploaded initial application documents (APPLICATION_FORM, DPR, PPA, FSA, APPROVALS)
    /// into documents.json and logs the upload in PIEP_AUDIT_LOGS.
    /// </summary>
    Task<List<ProjectDocument>> RegisterProposalDocumentsAsync(
        int proposalId,
        List<UploadedFilePayload> uploadedFiles,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks/assigns an officer (ED -> HOU -> EA_OFFICER / PROJECT_OFFICER / LEGAL_OFFICER)
    /// on a proposal (PIEP_OFFICER_ASSIGNMENTS), retiring any previous holder of that role.
    /// </summary>
    Task<(LoanProposal Proposal, OfficerAssignment Assignment)> AssignOfficerAsync(
        AssignOfficerRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mirrors SP_SUBMIT_UNIT_REVIEW: upserts EA_UNIT / PROJECT_UNIT review; generates P/010001-formatted ProposalNo,
    /// moves CurrentStage to REGISTERED, and logs a registration email (To: Borrower, CC: HOU & ED) ONLY when BOTH units accept.
    /// </summary>
    Task<(LoanProposal Proposal, string? ProposalNo, string Message)> SubmitUnitReviewAsync(
        int proposalId,
        ReviewUnitType unitType,
        ReviewStatus status,
        string remarks,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Transitions a proposal across post-registration lifecycle stages with full audit & email logging.
    /// </summary>
    Task<LoanProposal> AdvanceProposalStageAsync(
        AdvanceStageRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mirrors SP_TRANSFER_OFFICER_RIGHTS.
    /// </summary>
    Task<(bool Success, string Status)> TransferOfficerRightsAsync(
        int proposalId,
        int oldOfficerId,
        int newOfficerId,
        AssignedOfficerRole assignedRole,
        string remarks,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    string GenerateMakerCheckerESignHash(int threadId, int batchNo, string checkerName, DateTime signedOnUtc);
}
