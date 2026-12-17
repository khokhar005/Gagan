namespace PIEP.Models.Enums;

/// <summary>
/// POC Demo Role Switcher personas (POC_BLUEPRINT.md Section 2).
/// </summary>
public enum DemoRole
{
    BorrowerMaker,
    BorrowerChecker,
    ED_Projects,
    ED_BDU,
    HOU,
    EA_Officer,
    Project_Officer,
    Legal_Officer
}

/// <summary>
/// PIEP_LOAN_PROPOSALS.CURRENT_STAGE CHECK constraint.
/// </summary>
public enum ProposalStage
{
    DRAFT,
    SUBMITTED,
    ED_ROUTED,
    HOU_REVIEW,
    REVISION_REQ,
    REGISTERED,
    FASC_SCREENING,
    FASC_SHORTLISTED,
    DETAILED_APPRAISAL,
    SANCTIONED,
    ACTIVE_MONITORING,
    CLOSED,
    REJECTED
}

/// <summary>
/// PIEP_LOAN_PROPOSALS.TECHNOLOGY_TYPE CHECK constraint.
/// </summary>
public enum TechnologyType
{
    CONVENTIONAL,
    SOLAR_WIND,
    NEW_TECH_BDU
}

/// <summary>
/// PIEP_PROPOSAL_UNIT_REVIEWS.UNIT_TYPE CHECK constraint.
/// </summary>
public enum ReviewUnitType
{
    EA_UNIT,
    PROJECT_UNIT
}

/// <summary>
/// PIEP_PROPOSAL_UNIT_REVIEWS.REVIEW_STATUS CHECK constraint.
/// </summary>
public enum ReviewStatus
{
    PENDING,
    ACCEPTED,
    REJECTED,
    REVISE
}

/// <summary>
/// PIEP_INFO_REQUEST_THREADS.STAGE_NAME CHECK constraint.
/// </summary>
public enum QueryStage
{
    FASC_SCREENING,
    DETAILED_APPRAISAL,
    MONITORING
}

/// <summary>
/// PIEP_INFO_REQUEST_THREADS.REQUEST_TYPE CHECK constraint.
/// </summary>
public enum QueryRequestType
{
    NEW_INFO,
    PENDING_INFO,
    CLARIFICATION,
    TRANCHE1_FEE
}

/// <summary>
/// PIEP_INFO_REQUEST_THREADS.THREAD_STATUS CHECK constraint.
/// </summary>
public enum ThreadStatus
{
    OPEN,
    BORROWER_SUBMITTED,
    CLARIFY,
    ACCEPTED_LOGGED
}

/// <summary>
/// PIEP_SUBMISSION_BATCHES.BATCH_STATUS CHECK constraint.
/// </summary>
public enum BatchStatus
{
    MAKER_DRAFT,
    PENDING_CHECKER,
    SUBMITTED_TO_PFC,
    CLARIFY_RETURNED,
    ACCEPTED
}

/// <summary>
/// PIEP_PROJECT_DOCUMENTS.DOC_CATEGORY CHECK constraint.
/// </summary>
public enum DocCategory
{
    APPLICATION_FORM,
    DPR,
    PPA,
    FSA,
    APPROVALS,
    QUERY_LETTER,
    SANCTION_LETTER,
    LOAN_AGREEMENT,
    TRA_AGREEMENT,
    PROJECT_CONTRACT,
    REVENUE_CONTRACT,
    AMENDMENT,
    DISBURSEMENT,
    LIE_PMA_REPORT,
    LFA_REPORT,
    CHAT_ATTACHMENT,
    OTHER
}

/// <summary>
/// PIEP_PROJECT_DOCUMENTS.UPLOADED_BY_ROLE CHECK constraint.
/// </summary>
public enum DocumentUploaderRole
{
    BORROWER,
    PROJECT_UNIT,
    EA_UNIT,
    LEGAL_UNIT
}

/// <summary>
/// PIEP_CHAT_MESSAGES.CHANNEL_TYPE CHECK constraint.
/// </summary>
public enum ChatChannelType
{
    BORROWER_PFC,
    INTERNAL_PFC
}

/// <summary>
/// PIEP_CHAT_MESSAGES.SENDER_TYPE CHECK constraint.
/// </summary>
public enum ChatSenderType
{
    BORROWER,
    PFC_OFFICER,
    SYSTEM
}

/// <summary>
/// PIEP_CHAT_READ_RECEIPTS.READER_TYPE CHECK constraint.
/// </summary>
public enum ChatReaderType
{
    BORROWER,
    PFC_OFFICER
}

/// <summary>
/// PIEP_BORROWER_USERS.ROLE_TYPE CHECK constraint.
/// </summary>
public enum BorrowerRoleType
{
    CHECKER_AUTH,
    MAKER,
    SUB_DELEGATE
}

/// <summary>
/// PIEP_PFC_OFFICERS.UNIT_NAME CHECK constraint.
/// </summary>
public enum OfficerUnit
{
    EA,
    PROJECT,
    BDU,
    LEGAL,
    REGIONAL,
    ADMIN
}

/// <summary>
/// PIEP_PFC_OFFICERS.DESIGNATION_ROLE CHECK constraint.
/// </summary>
public enum OfficerDesignationRole
{
    ED,
    HOU,
    DEALING_OFFICER,
    LEGAL_OFFICER,
    ADMIN
}

/// <summary>
/// PIEP_OFFICER_ASSIGNMENTS.ASSIGNED_ROLE CHECK constraint.
/// </summary>
public enum AssignedOfficerRole
{
    ED,
    HOU,
    PROJECT_OFFICER,
    EA_OFFICER,
    LEGAL_OFFICER
}

/// <summary>
/// PIEP_EMAIL_QUEUE.STATUS CHECK constraint.
/// </summary>
public enum EmailQueueStatus
{
    PENDING,
    SENT,
    FAILED
}
