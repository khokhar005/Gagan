using PIEP.Models.Enums;

namespace PIEP.Models.Entities;

/// <summary>
/// Maps 1:1 to PIEP_INFO_REQUEST_THREADS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class InfoRequestThread
{
    public int ThreadId { get; set; }
    public int ProposalId { get; set; }
    public QueryStage StageName { get; set; }
    public QueryRequestType RequestType { get; set; }
    public string SubjectLine { get; set; } = string.Empty;
    public string QueryText { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public int RaisedByOfficer { get; set; }
    public string RaisedByOfficerName { get; set; } = string.Empty;
    public ThreadStatus ThreadStatus { get; set; } = ThreadStatus.OPEN;
    public DateTime? DueDate { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedOn { get; set; }
    public List<SubmissionBatch> Batches { get; set; } = new();
}

/// <summary>
/// Maps 1:1 to PIEP_SUBMISSION_BATCHES in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class SubmissionBatch
{
    public int BatchId { get; set; }
    public int ThreadId { get; set; }
    public int BatchNo { get; set; }
    public string ResponseRemarks { get; set; } = string.Empty;
    public bool IsPhysicalSub { get; set; }
    public int MakerUserId { get; set; }
    public string MakerName { get; set; } = string.Empty;
    public DateTime MakerSavedOn { get; set; } = DateTime.UtcNow;
    public int? CheckerUserId { get; set; }
    public string? CheckerName { get; set; }
    public DateTime? CheckerSignedOn { get; set; }
    public string? ESignHash { get; set; }
    public BatchStatus BatchStatus { get; set; } = BatchStatus.MAKER_DRAFT;
    public string? OfficerRemarks { get; set; }
    public int? ReviewedByOfficer { get; set; }
    public string? ReviewedByOfficerName { get; set; }
    public DateTime? ReviewedOn { get; set; }
    public List<int> AttachedDocIds { get; set; } = new();
}

/// <summary>
/// Maps 1:1 to PIEP_PROJECT_DOCUMENTS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class ProjectDocument
{
    public int DocId { get; set; }
    public int ProposalId { get; set; }
    public int? ThreadId { get; set; }
    public int? BatchId { get; set; }
    public DocCategory DocCategory { get; set; }
    public string? PeriodOrRef { get; set; }
    public string? Remarks { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StorageRelPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Sha256Checksum { get; set; } = string.Empty;
    public DocumentUploaderRole UploadedByRole { get; set; }
    public int UploadedById { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public DateTime UploadedOn { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}

/// <summary>
/// Maps 1:1 to PIEP_CHAT_MESSAGES in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class ChatMessage
{
    public int MessageId { get; set; }
    public int ProposalId { get; set; }
    public int? LinkedThreadId { get; set; }
    public ChatChannelType ChannelType { get; set; }
    public ChatSenderType SenderType { get; set; }
    public int SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public int? AttachmentDocId { get; set; }
    public string? AttachmentFileName { get; set; }
    public DateTime SentOn { get; set; } = DateTime.UtcNow;
    public string IpAddress { get; set; } = "127.0.0.1";
    public List<ChatReadReceipt> ReadBy { get; set; } = new();
}

/// <summary>
/// Maps 1:1 to PIEP_CHAT_READ_RECEIPTS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class ChatReadReceipt
{
    public int ReceiptId { get; set; }
    public int MessageId { get; set; }
    public ChatReaderType ReaderType { get; set; }
    public int ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public DateTime ReadOn { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps 1:1 to PIEP_AUDIT_LOGS in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class AuditLog
{
    public int AuditId { get; set; }
    public int? ProposalId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string PerformedByType { get; set; } = string.Empty;
    public int PerformedById { get; set; }
    public string PerformedByRole { get; set; } = string.Empty;
    public string PerformedByName { get; set; } = string.Empty;
    public string IpAddress { get; set; } = "127.0.0.1";
    public DateTime PerformedOn { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Maps 1:1 to PIEP_EMAIL_QUEUE in 01_PIEP_SCHEMA_DDL.sql.
/// </summary>
public class EmailNotification
{
    public int EmailId { get; set; }
    public int? ProposalId { get; set; }
    public string ProposalRef { get; set; } = string.Empty;
    public string ToEmails { get; set; } = string.Empty;
    public string? CcEmails { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public string TriggeredByAction { get; set; } = string.Empty;
    public EmailQueueStatus Status { get; set; } = EmailQueueStatus.SENT;
    public int RetryCount { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? SentOn { get; set; } = DateTime.UtcNow;
}
