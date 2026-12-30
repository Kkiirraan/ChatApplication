using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Infrastructure.Repositories;

public sealed class MessageRepository : IMessageRepository
{
    private readonly MessageDbContext _dbContext;

    public MessageRepository(MessageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Message?> GetByIdAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Messages
            .FirstOrDefaultAsync(
                message => message.Id == messageId,
                cancellationToken);
    }

    public Task<Message?> GetReplyTargetAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Messages
            .FirstOrDefaultAsync(
                message => message.Id == messageId,
                cancellationToken);
    }

    public Task<List<Message>> GetMessagesAsync(
        Guid conversationId,
        DateTime? beforeSentAtUtc,
        Guid? beforeMessageId,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Messages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == conversationId);

        if (beforeSentAtUtc.HasValue && beforeMessageId.HasValue)
        {
            var cursorTime = beforeSentAtUtc.Value;
            var cursorId = beforeMessageId.Value;

            query = query.Where(message =>
                message.SentAtUtc < cursorTime ||
                (message.SentAtUtc == cursorTime &&
                 message.Id.CompareTo(cursorId) < 0));
        }

        return query
            .OrderByDescending(message => message.SentAtUtc)
            .ThenByDescending(message => message.Id)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<MessageReaction?> GetReactionAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.MessageReactions
            .FirstOrDefaultAsync(
                reaction =>
                    reaction.MessageId == messageId &&
                    reaction.UserId == userId,
                cancellationToken);
    }

    public Task<MessageReceipt?> GetReceiptAsync(
        Guid messageId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.MessageReceipts
            .FirstOrDefaultAsync(
                receipt =>
                    receipt.MessageId == messageId &&
                    receipt.UserId == userId,
                cancellationToken);
    }

    public void Add(Message message)
    {
        _dbContext.Messages.Add(message);
    }

    public void AddReaction(MessageReaction reaction)
    {
        _dbContext.MessageReactions.Add(reaction);
    }

    public void RemoveReaction(MessageReaction reaction)
    {
        _dbContext.MessageReactions.Remove(reaction);
    }

    public void AddReceipt(MessageReceipt receipt)
    {
        _dbContext.MessageReceipts.Add(receipt);
    }
}