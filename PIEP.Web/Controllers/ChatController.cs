using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using PIEP.BLL.Interfaces;
using PIEP.DAL.Interfaces;
using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;
using PIEP.Web.Hubs;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Controllers;

public class ChatController : Controller
{
    private readonly IChatService _chatService;
    private readonly IDocumentRepository _documentRepo;
    private readonly IDemoRoleAccessor _roleAccessor;
    private readonly ILocalFileStorageHelper _fileStorage;
    private readonly IHubContext<ProposalChatHub> _hubContext;

    public ChatController(
        IChatService chatService,
        IDocumentRepository documentRepo,
        IDemoRoleAccessor roleAccessor,
        ILocalFileStorageHelper fileStorage,
        IHubContext<ProposalChatHub> hubContext)
    {
        _chatService = chatService;
        _documentRepo = documentRepo;
        _roleAccessor = roleAccessor;
        _fileStorage = fileStorage;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<IActionResult> History(int proposalId, ChatChannelType channel, CancellationToken cancellationToken)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        try
        {
            var newlyRead = await _chatService.MarkChannelReadAsync(proposalId, channel, actor, cancellationToken);
            if (newlyRead.Count > 0)
            {
                await _hubContext.Clients
                    .Group(ProposalChatHub.GetGroupName(proposalId, channel))
                    .SendAsync("MessagesRead", new
                    {
                        proposalId,
                        channelType = channel.ToString(),
                        messageIds = newlyRead,
                        readerName = actor.FullName
                    }, cancellationToken);
            }

            var messages = await _chatService.GetChannelHistoryAsync(proposalId, channel, actor, cancellationToken);
            return Json(new
            {
                success = true,
                currentActorId = actor.ActorId,
                currentSenderType = actor.IsPfcInternal ? ChatSenderType.PFC_OFFICER.ToString() : ChatSenderType.BORROWER.ToString(),
                messages
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromBody] SendChatRestRequest request, CancellationToken cancellationToken)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        try
        {
            var saved = await _chatService.SaveMessageAsync(
                request.ProposalId,
                request.ChannelType,
                request.MessageText,
                request.AttachmentDocId,
                request.AttachmentFileName,
                actor,
                ip,
                cancellationToken);

            await _hubContext.Clients
                .Group(ProposalChatHub.GetGroupName(request.ProposalId, request.ChannelType))
                .SendAsync("ReceiveMessage", saved, cancellationToken);

            return Json(new { success = true, message = saved });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LocalFileStorageHelper.MaxFileSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes)]
    public async Task<IActionResult> UploadAttachment(
        [FromForm] int proposalId,
        [FromForm] ChatChannelType channelType,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        if (channelType == ChatChannelType.INTERNAL_PFC && !actor.IsPfcInternal)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = "Access denied to INTERNAL_PFC channel." });
        }

        if (file is null || file.Length == 0)
            return BadRequest(new { success = false, message = "Please select a file to attach." });

        try
        {
            var payload = await _fileStorage.SaveProposalFileAsync(
                proposalId,
                file,
                DocCategory.CHAT_ATTACHMENT,
                $"Chat ({channelType})",
                "Inline chat attachment",
                cancellationToken);

            var uploaderRole = actor.IsPfcInternal
                ? actor.Role switch
                {
                    DemoRole.Legal_Officer => DocumentUploaderRole.LEGAL_UNIT,
                    DemoRole.EA_Officer => DocumentUploaderRole.EA_UNIT,
                    _ => DocumentUploaderRole.PROJECT_UNIT
                }
                : DocumentUploaderRole.BORROWER;

            var savedDoc = await _documentRepo.AddAsync(new ProjectDocument
            {
                ProposalId = proposalId,
                DocCategory = DocCategory.CHAT_ATTACHMENT,
                PeriodOrRef = $"Chat ({channelType})",
                Remarks = "Uploaded via Proposal Instant Chat",
                OriginalFileName = payload.OriginalFileName,
                StorageRelPath = payload.StorageRelPath,
                FileSizeBytes = payload.FileSizeBytes,
                Sha256Checksum = payload.Sha256Checksum,
                UploadedByRole = uploaderRole,
                UploadedById = actor.ActorId,
                UploadedByName = actor.FullName,
                UploadedOn = DateTime.UtcNow
            }, cancellationToken);

            return Json(new
            {
                success = true,
                docId = savedDoc.DocId,
                originalFileName = savedDoc.OriginalFileName,
                fileSizeBytes = savedDoc.FileSizeBytes
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PromoteToQuery([FromBody] PromoteChatToQueryRequest request, CancellationToken cancellationToken)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        try
        {
            var thread = await _chatService.PromoteMessageToQueryAsync(request, actor, ip, cancellationToken);
            return Json(new
            {
                success = true,
                threadId = thread.ThreadId,
                message = $"Chat message promoted to Formal Query #{thread.ThreadId} ({thread.StageName}) and Borrower notified!"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Transcript(int proposalId, ChatChannelType channel = ChatChannelType.BORROWER_PFC, CancellationToken cancellationToken = default)
    {
        var actor = _roleAccessor.GetCurrentUser(HttpContext);
        try
        {
            var vm = await _chatService.GetTranscriptAsync(proposalId, channel, actor, cancellationToken);
            if (vm is null) return NotFound();
            return View(vm);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Access Denied: INTERNAL_PFC transcript is restricted to PFC Internal Officers.");
        }
    }
}
