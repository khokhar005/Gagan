using System.ComponentModel.DataAnnotations;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.Models.ViewModels;

public class PromoteChatToQueryRequest
{
    public int ProposalId { get; set; }
    public int MessageId { get; set; }
    public QueryStage StageName { get; set; } = QueryStage.FASC_SCREENING;
    public QueryRequestType RequestType { get; set; } = QueryRequestType.CLARIFICATION;
    public string? SubjectLine { get; set; }
}

public class SendChatRestRequest
{
    public int ProposalId { get; set; }
    public ChatChannelType ChannelType { get; set; } = ChatChannelType.BORROWER_PFC;

    [Required]
    public string MessageText { get; set; } = string.Empty;

    public int? AttachmentDocId { get; set; }
    public string? AttachmentFileName { get; set; }
}

public class ChatTranscriptViewModel
{
    public LoanProposal Proposal { get; set; } = new();
    public ChatChannelType ChannelType { get; set; }
    public List<ChatMessage> Messages { get; set; } = new();
    public DemoUserContext CurrentUser { get; set; } = new();
    public DateTime GeneratedOn { get; set; } = DateTime.UtcNow;
}

public class UploadVaultDocumentRequest
{
    public int ProposalId { get; set; }
    public DocCategory DocCategory { get; set; }

    [StringLength(100)]
    public string? PeriodOrRef { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }
}

public class AddAmendmentRequest
{
    public int ProposalId { get; set; }

    [Required]
    public DateTime AmendmentDate { get; set; } = DateTime.Today;

    [Required, StringLength(500)]
    public string Particulars { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Remarks { get; set; }
}

public class TransferOfficerRequest
{
    public int ProposalId { get; set; }
    public int OldOfficerId { get; set; }
    public int NewOfficerId { get; set; }
    public AssignedOfficerRole AssignedRole { get; set; } = AssignedOfficerRole.PROJECT_OFFICER;

    [Required, StringLength(500)]
    public string HandoverRemarks { get; set; } = string.Empty;
}

public class OnePagerOfficerItem
{
    public AssignedOfficerRole AssignedRole { get; set; }
    public string EmpCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public OfficerUnit UnitName { get; set; }
    public string EmailId { get; set; } = string.Empty;
    public DateTime AssignedOn { get; set; }
}

public class CentralOnePagerPageViewModel
{
    public string? SearchTerm { get; set; }
    public bool SearchExecuted { get; set; }
    public LoanProposal? Proposal { get; set; }
    public List<OnePagerOfficerItem> CurrentOfficers { get; set; } = new();
    public List<ProjectDocument> ActiveDocuments { get; set; } = new();
    public List<LoanProposal> AllProposalsIndex { get; set; } = new();
    public DemoUserContext CurrentUser { get; set; } = new();
}

public class HandoverConsoleViewModel
{
    public List<LoanProposal> Proposals { get; set; } = new();
    public List<PfcOfficer> AllOfficers { get; set; } = new();
    public DemoUserContext CurrentUser { get; set; } = new();
}
