using PIEP.DAL.Interfaces;
using PIEP.DAL.Storage;
using PIEP.Models.Entities;
using PIEP.Models.Enums;

namespace PIEP.DAL.Repositories;

public class JsonChatRepository : IChatRepository
{
    private readonly JsonFileStore<ChatMessage> _store;

    public JsonChatRepository(JsonStorageOptions options)
    {
        _store = new JsonFileStore<ChatMessage>(options.GetFilePath("chat_messages.json"));
    }

    public async Task<List<ChatMessage>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.OrderBy(m => m.SentOn).ToList();
    }

    public async Task<List<ChatMessage>> GetByProposalIdAsync(
        int proposalId,
        ChatChannelType? channel = null,
        CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        var query = items.Where(m => m.ProposalId == proposalId);
        if (channel.HasValue)
        {
            query = query.Where(m => m.ChannelType == channel.Value);
        }

        return query.OrderBy(m => m.SentOn).ToList();
    }

    public async Task<ChatMessage?> GetByIdAsync(int messageId, CancellationToken cancellationToken = default)
    {
        var items = await _store.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return items.FirstOrDefault(m => m.MessageId == messageId);
    }

    public Task<ChatMessage> AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            message.MessageId = items.Count == 0 ? 1 : items.Max(m => m.MessageId) + 1;
            if (message.SentOn == default)
                message.SentOn = DateTime.UtcNow;
            items.Add(message);
            return message;
        }, cancellationToken);
    }

    public Task MarkReadAsync(int messageId, ChatReadReceipt receipt, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var msg = items.FirstOrDefault(m => m.MessageId == messageId);
            if (msg is null) return false;

            var alreadyRead = msg.ReadBy.Any(r =>
                r.ReaderType == receipt.ReaderType &&
                r.ReaderId == receipt.ReaderId);

            if (!alreadyRead)
            {
                receipt.ReceiptId = msg.ReadBy.Count == 0 ? 1 : msg.ReadBy.Max(r => r.ReceiptId) + 1;
                receipt.MessageId = messageId;
                receipt.ReadOn = DateTime.UtcNow;
                msg.ReadBy.Add(receipt);
            }

            return true;
        }, cancellationToken);
    }

    public Task<List<int>> MarkChannelReadAsync(
        int proposalId,
        ChatChannelType channel,
        ChatReaderType readerType,
        int readerId,
        string readerName,
        CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var newlyReadIds = new List<int>();
            var matching = items.Where(m => m.ProposalId == proposalId && m.ChannelType == channel);

            foreach (var msg in matching)
            {
                // Skip messages authored by the same actor
                var isSameSender =
                    (readerType == ChatReaderType.PFC_OFFICER && msg.SenderType == ChatSenderType.PFC_OFFICER && msg.SenderId == readerId) ||
                    (readerType == ChatReaderType.BORROWER && msg.SenderType == ChatSenderType.BORROWER && msg.SenderId == readerId);
                if (isSameSender) continue;

                var alreadyRead = msg.ReadBy.Any(r => r.ReaderType == readerType && r.ReaderId == readerId);
                if (!alreadyRead)
                {
                    msg.ReadBy.Add(new ChatReadReceipt
                    {
                        ReceiptId = msg.ReadBy.Count == 0 ? 1 : msg.ReadBy.Max(r => r.ReceiptId) + 1,
                        MessageId = msg.MessageId,
                        ReaderType = readerType,
                        ReaderId = readerId,
                        ReaderName = readerName,
                        ReadOn = DateTime.UtcNow
                    });
                    newlyReadIds.Add(msg.MessageId);
                }
            }

            return newlyReadIds;
        }, cancellationToken);
    }

    public Task<bool> LinkMessageToThreadAsync(int messageId, int threadId, CancellationToken cancellationToken = default)
    {
        return _store.MutateAsync(items =>
        {
            var msg = items.FirstOrDefault(m => m.MessageId == messageId);
            if (msg is null) return false;
            msg.LinkedThreadId = threadId;
            return true;
        }, cancellationToken);
    }
}
