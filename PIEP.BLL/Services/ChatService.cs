using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Services;

public class ChatService : IChatService
{
    private readonly IChatRepository _chatRepo;
    private readonly IProposalRepository _proposalRepo;
    private readonly IDocumentRepository _documentRepo;
    private readonly IQueryWorkflowService _queryWorkflowService;
    private readonly IAuditAndEmailService _auditAndEmail;

    public ChatService(
        IChatRepository chatRepo,
        IProposalRepository proposalRepo,
        IDocumentRepository documentRepo,
        IQueryWorkflowService queryWorkflowService,
        IAuditAndEmailService auditAndEmail)
    {
        _chatRepo = chatRepo;
        _proposalRepo = proposalRepo;
        _documentRepo = documentRepo;
        _queryWorkflowService = queryWorkflowService;
        _auditAndEmail = auditAndEmail;
    }

    public async Task<List<ChatMessage>> GetChannelHistoryAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default)
    {
        EnforceChannelAccess(channel, actor);

        var messages = await _chatRepo.GetByProposalIdAsync(proposalId, channel, cancellationToken).ConfigureAwait(false);
        // Enrich attachment filenames from documents.json if missing
        var docs = await _documentRepo.GetByProposalIdAsync(proposalId, null, cancellationToken).ConfigureAwait(false);
        var docMap = docs.ToDictionary(d => d.DocId, d => d.OriginalFileName);

        foreach (var m in messages)
        {
            if (m.AttachmentDocId.HasValue && string.IsNullOrWhiteSpace(m.AttachmentFileName) &&
                docMap.TryGetValue(m.AttachmentDocId.Value, out var name))
            {
                m.AttachmentFileName = name;
            }
        }

        return messages;
    }

    public async Task<ChatMessage> SaveMessageAsync(
        int proposalId,
        ChatChannelType channel,
        string messageText,
        int? attachmentDocId,
        string? attachmentFileName,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        EnforceChannelAccess(channel, actor);

        var text = (messageText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text) && !attachmentDocId.HasValue)
            throw new InvalidOperationException("Message text or attachment is required.");

        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(attachmentFileName))
        {
            text = $"Shared attachment: {attachmentFileName}";
        }

        var message = new ChatMessage
        {
            ProposalId = proposalId,
            ChannelType = channel,
            SenderType = actor.IsPfcInternal ? ChatSenderType.PFC_OFFICER : ChatSenderType.BORROWER,
            SenderId = actor.ActorId,
            SenderName = actor.FullName,
            SenderRole = actor.RoleKey,
            MessageText = text,
            AttachmentDocId = attachmentDocId,
            AttachmentFileName = attachmentFileName,
            SentOn = DateTime.UtcNow,
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress
        };

        // Persist to /App_Data/chat_messages.json BEFORE SignalR broadcast
        var saved = await _chatRepo.AddMessageAsync(message, cancellationToken).ConfigureAwait(false);
        return saved;
    }

    public Task<List<int>> MarkChannelReadAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default)
    {
        EnforceChannelAccess(channel, actor);

        var readerType = actor.IsPfcInternal ? ChatReaderType.PFC_OFFICER : ChatReaderType.BORROWER;
        return _chatRepo.MarkChannelReadAsync(proposalId, channel, readerType, actor.ActorId, actor.FullName, cancellationToken);
    }

    public async Task<InfoRequestThread> PromoteMessageToQueryAsync(
        PromoteChatToQueryRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!actor.IsPfcInternal)
            throw new UnauthorizedAccessException("Only PFC Officers can promote chat messages to Formal Queries.");

        var msg = await _chatRepo.GetByIdAsync(request.MessageId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Chat message #{request.MessageId} not found.");

        if (msg.ProposalId != request.ProposalId)
            throw new InvalidOperationException("Chat message does not belong to this proposal.");

        var subject = string.IsNullOrWhiteSpace(request.SubjectLine)
            ? $"Promoted from Chat (#{msg.MessageId}): {(msg.MessageText.Length > 70 ? msg.MessageText[..70] + "..." : msg.MessageText)}"
            : request.SubjectLine.Trim();

        var queryText = $"[Promoted from {msg.ChannelType} Chat Message #{msg.MessageId} sent by {msg.SenderName} on {msg.SentOn.ToLocalTime():dd MMM yyyy hh:mm tt}]\n\n{msg.MessageText}";

        var thread = await _queryWorkflowService.RaiseQueryAsync(new RaiseQueryRequest
        {
            ProposalId = request.ProposalId,
            StageName = request.StageName,
            RequestType = request.RequestType,
            SubjectLine = subject,
            QueryText = queryText,
            DueDate = DateTime.UtcNow.AddDays(7)
        }, null, actor, ipAddress, cancellationToken).ConfigureAwait(false);

        await _chatRepo.LinkMessageToThreadAsync(msg.MessageId, thread.ThreadId, cancellationToken).ConfigureAwait(false);

        await _auditAndEmail.LogAuditAsync(
            request.ProposalId,
            "CHAT_MESSAGE",
            "PROMOTED_TO_FORMAL_QUERY",
            $"Message #{msg.MessageId}",
            $"Linked to Formal Query Thread #{thread.ThreadId}",
            actor,
            ipAddress,
            cancellationToken).ConfigureAwait(false);

        return thread;
    }

    public async Task<ChatTranscriptViewModel?> GetTranscriptAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default)
    {
        EnforceChannelAccess(channel, actor);

        var proposal = await _proposalRepo.GetByIdAsync(proposalId, cancellationToken).ConfigureAwait(false);
        if (proposal is null) return null;

        var messages = await GetChannelHistoryAsync(proposalId, channel, actor, cancellationToken).ConfigureAwait(false);

        return new ChatTranscriptViewModel
        {
            Proposal = proposal,
            ChannelType = channel,
            Messages = messages,
            CurrentUser = actor,
            GeneratedOn = DateTime.UtcNow
        };
    }

    private static void EnforceChannelAccess(ChatChannelType channel, DemoUserContext actor)
    {
        if (channel == ChatChannelType.INTERNAL_PFC && !actor.IsPfcInternal)
        {
            throw new UnauthorizedAccessException("Access Denied: INTERNAL_PFC channel is strictly restricted to PFC Internal Officers.");
        }
    }
}
