using ChatApplication.MessageService.Domain.Entities;

namespace ChatApplication.MessageService.Application.Interfaces.Repositories;

public interface IMessageRepository
{
    Task<Message?> GetByIdAsync(
        Guid messageId,
        CancellationToken cancellationToken);

    Task<List<Message>> GetMessagesAsync(
        Guid conversationId,
        DateTime? beforeSentAtUtc,
        Guid? beforeMessageId,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Message?> GetReplyTargetAsync(
        Guid messageId,
        CancellationToken cancellationToken);

    Task<MessageReaction?> GetReactionAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<MessageReceipt?> GetReceiptAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken);

    void Add(Message message);

    void AddReaction(MessageReaction reaction);

    void AddReceipt(MessageReceipt receipt);
    void RemoveReaction(MessageReaction reaction);
}