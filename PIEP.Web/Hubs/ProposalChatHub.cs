using Microsoft.AspNetCore.SignalR;
using PIEP.BLL.Interfaces;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;
using PIEP.Web.Infrastructure;

namespace PIEP.Web.Hubs;

public class ProposalChatHub : Hub
{
    private readonly IChatService _chatService;
    private readonly IDemoRoleAccessor _roleAccessor;

    public ProposalChatHub(IChatService chatService, IDemoRoleAccessor roleAccessor)
    {
        _chatService = chatService;
        _roleAccessor = roleAccessor;
    }

    public async Task JoinProposalRoom(int proposalId, string channelType)
    {
        var currentUser = ResolveCurrentUser();
        var channel = ParseChannel(channelType);

        // Strict server-side RBAC: Borrowers cannot subscribe to INTERNAL_PFC SignalR rooms
        if (channel == ChatChannelType.INTERNAL_PFC && !currentUser.IsPfcInternal)
        {
            throw new HubException("Access denied: INTERNAL_PFC channel is restricted to PFC Internal Officers.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(proposalId, channel));
    }

    public Task LeaveProposalRoom(int proposalId, string channelType)
    {
        var channel = ParseChannel(channelType);
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(proposalId, channel));
    }

    public async Task<PIEP.Models.Entities.ChatMessage> SendMessage(
        int proposalId,
        string channelType,
        string messageText,
        int? attachmentDocId = null,
        string? attachmentFileName = null)
    {
        var httpContext = Context.GetHttpContext();
        var currentUser = ResolveCurrentUser();
        var channel = ParseChannel(channelType);
        var ip = httpContext?.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        // Persist to /App_Data/chat_messages.json BEFORE broadcasting
        var saved = await _chatService.SaveMessageAsync(
            proposalId,
            channel,
            messageText,
            attachmentDocId,
            attachmentFileName,
            currentUser,
            ip);

        await Clients.Group(GetGroupName(proposalId, channel)).SendAsync("ReceiveMessage", saved);
        return saved;
    }

    public async Task MarkChannelRead(int proposalId, string channelType)
    {
        var currentUser = ResolveCurrentUser();
        var channel = ParseChannel(channelType);

        var newlyReadIds = await _chatService.MarkChannelReadAsync(proposalId, channel, currentUser);
        if (newlyReadIds.Count > 0)
        {
            await Clients.Group(GetGroupName(proposalId, channel)).SendAsync("MessagesRead", new
            {
                proposalId,
                channelType = channel.ToString(),
                messageIds = newlyReadIds,
                readerName = currentUser.FullName
            });
        }
    }

    public static string GetGroupName(int proposalId, ChatChannelType channel) =>
        $"proposal-{proposalId}-{channel}";

    private DemoUserContext ResolveCurrentUser()
    {
        var httpContext = Context.GetHttpContext()
            ?? throw new HubException("Unable to resolve HTTP context for SignalR connection.");
        return _roleAccessor.GetCurrentUser(httpContext);
    }

    private static ChatChannelType ParseChannel(string channelType)
    {
        return Enum.TryParse<ChatChannelType>(channelType, true, out var parsed)
            ? parsed
            : ChatChannelType.BORROWER_PFC;
    }
}
