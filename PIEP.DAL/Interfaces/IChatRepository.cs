using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Interfaces;

public interface IChatRepository
{
    Task<List<ChatMessage>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<ChatMessage>> GetByProposalIdAsync(
        int proposalId,
        ChatChannelType? channel = null,
        CancellationToken cancellationToken = default);
    Task<ChatMessage?> GetByIdAsync(int messageId, CancellationToken cancellationToken = default);
    Task<ChatMessage> AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);
    Task MarkReadAsync(int messageId, ChatReadReceipt receipt, CancellationToken cancellationToken = default);
    Task<List<int>> MarkChannelReadAsync(
        int proposalId,
        ChatChannelType channel,
        ChatReaderType readerType,
        int readerId,
        string readerName,
        CancellationToken cancellationToken = default);
    Task<bool> LinkMessageToThreadAsync(int messageId, int threadId, CancellationToken cancellationToken = default);
}
