using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IChatService
{
    Task<List<ChatMessage>> GetChannelHistoryAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default);

    Task<ChatMessage> SaveMessageAsync(
        int proposalId,
        ChatChannelType channel,
        string messageText,
        int? attachmentDocId,
        string? attachmentFileName,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<List<int>> MarkChannelReadAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default);

    Task<InfoRequestThread> PromoteMessageToQueryAsync(
        PromoteChatToQueryRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<ChatTranscriptViewModel?> GetTranscriptAsync(
        int proposalId,
        ChatChannelType channel,
        DemoUserContext actor,
        CancellationToken cancellationToken = default);
}
