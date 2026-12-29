using ChatApplication.MessageService.Application.DTOs.Messages;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class MessageService : IMessageService
{
    private readonly IMessageDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public MessageService(
        IMessageDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    // ----------------------------------------------------
    // SEND MESSAGE
    // ----------------------------------------------------

    public async Task<MessageResponseDto> SendMessageAsync(
        SendMessageDto request,
        CancellationToken cancellationToken = default)
    {
        var senderId = _currentUserService.UserId;

        await EnsureActiveMemberAsync(
            request.ConversationId,
            senderId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BusinessException(
                "Message content cannot be empty.");
        }

        if (request.Content.Length > 1_000_000)
        {
            throw new BusinessException(
                "Message content is too large.");
        }

        if (request.ReplyToMessageId.HasValue)
        {
            var replyMessage = await _dbContext.Messages
                .FirstOrDefaultAsync(
                    x => x.Id == request.ReplyToMessageId.Value &&
                         x.ConversationId == request.ConversationId &&
                         x.DeletedAtUtc == null,
                    cancellationToken);

            if (replyMessage is null)
            {
                throw new NotFoundException(
                    "Reply target was not found in this conversation.");
            }
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = request.ConversationId,
            SenderId = senderId,
            Type = request.Type,
            Content = request.Content,
            ReplyToMessageId = request.ReplyToMessageId,
            SentAtUtc = DateTime.UtcNow
        };

        _dbContext.Messages.Add(message);

        var conversation = await _dbContext.Conversations
            .FirstAsync(
                x => x.Id == request.ConversationId,
                cancellationToken);

        conversation.UpdatedAtUtc = message.SentAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMessage(message);
    }

    // ----------------------------------------------------
    // GET MESSAGE HISTORY
    // ----------------------------------------------------

    public async Task<IReadOnlyList<MessageResponseDto>> GetMessagesAsync(
        Guid conversationId,
        DateTime? beforeSentAtUtc = null,
        Guid? beforeMessageId = null,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        await EnsureActiveMemberAsync(
            conversationId,
            currentUserId,
            cancellationToken);

        if (pageSize < 1 || pageSize > 100)
        {
            throw new BusinessException(
                "Page size must be between 1 and 100.");
        }

        if (beforeSentAtUtc.HasValue != beforeMessageId.HasValue)
        {
            throw new BusinessException(
                "Both pagination cursor values must be provided together.");
        }

        var query = _dbContext.Messages
            .AsNoTracking()
            .Where(x =>
                x.ConversationId == conversationId &&
                x.DeletedAtUtc == null);

        if (beforeSentAtUtc.HasValue && beforeMessageId.HasValue)
        {
            var cursorTime = beforeSentAtUtc.Value;
            var cursorId = beforeMessageId.Value;

            query = query.Where(x =>
                x.SentAtUtc < cursorTime ||
                (x.SentAtUtc == cursorTime && x.Id.CompareTo(cursorId) < 0));
        }

        var messages = await query
            .OrderByDescending(x => x.SentAtUtc)
            .ThenByDescending(x => x.Id)
            .Take(pageSize)
            .Select(x => new MessageResponseDto(
                x.Id,
                x.ConversationId,
                x.SenderId,
                x.Type,
                x.Content,
                x.ReplyToMessageId,
                x.ForwardedFromMessageId,
                x.SentAtUtc,
                x.EditedAtUtc,
                x.DeletedAtUtc))
            .ToListAsync(cancellationToken);

        return messages;
    }

    // ----------------------------------------------------
    // EDIT MESSAGE
    // ----------------------------------------------------

    public async Task<MessageResponseDto> EditMessageAsync(
        Guid messageId,
        EditMessageDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BusinessException(
                "Message content cannot be empty.");
        }

        var message = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == messageId,
                cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureActiveMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (message.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "You can only edit your own messages.");
        }

        if (message.DeletedAtUtc != null)
        {
            throw new BusinessException(
                "Deleted messages cannot be edited.");
        }

        message.Content = request.Content;
        message.EditedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMessage(message);
    }

    // ----------------------------------------------------
    // DELETE MESSAGE
    // ----------------------------------------------------

    public async Task DeleteMessageAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == messageId,
                cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureActiveMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (message.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "You can only delete your own messages.");
        }

        if (message.DeletedAtUtc != null)
        {
            throw new BusinessException(
                "Message has already been deleted.");
        }

        // Soft delete: retain the database record.
        message.DeletedAtUtc = DateTime.UtcNow;
        message.Content = null;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ----------------------------------------------------
    // FORWARD MESSAGE
    // ----------------------------------------------------

    public async Task<MessageResponseDto> ForwardMessageAsync(
        ForwardMessageDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var originalMessage = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == request.OriginalMessageId &&
                     x.DeletedAtUtc == null,
                cancellationToken);

        if (originalMessage is null)
        {
            throw new NotFoundException(
                "Original message was not found.");
        }

        await EnsureActiveMemberAsync(
            originalMessage.ConversationId,
            currentUserId,
            cancellationToken);

        await EnsureActiveMemberAsync(
            request.TargetConversationId,
            currentUserId,
            cancellationToken);

        var forwardedMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = request.TargetConversationId,
            SenderId = currentUserId,
            Type = originalMessage.Type,
            Content = originalMessage.Content,
            ForwardedFromMessageId = originalMessage.Id,
            SentAtUtc = DateTime.UtcNow
        };

        _dbContext.Messages.Add(forwardedMessage);

        var targetConversation = await _dbContext.Conversations
            .FirstAsync(
                x => x.Id == request.TargetConversationId,
                cancellationToken);

        targetConversation.UpdatedAtUtc = forwardedMessage.SentAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMessage(forwardedMessage);
    }

    // ----------------------------------------------------
    // ADD REACTION
    // ----------------------------------------------------

    public async Task AddReactionAsync(
        AddReactionDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == request.MessageId &&
                     x.DeletedAtUtc == null,
                cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureActiveMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ReactionType) ||
            request.ReactionType.Length > 32)
        {
            throw new BusinessException(
                "Reaction must contain between 1 and 32 characters.");
        }

        var existingReaction = await _dbContext.MessageReactions
            .FirstOrDefaultAsync(
                x => x.MessageId == request.MessageId &&
                     x.UserId == currentUserId,
                cancellationToken);

        if (existingReaction is not null)
        {
            existingReaction.ReactionType =
                request.ReactionType.Trim();
        }
        else
        {
            var reaction = new MessageReaction
            {
                Id = Guid.NewGuid(),
                MessageId = request.MessageId,
                UserId = currentUserId,
                ReactionType = request.ReactionType.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            _dbContext.MessageReactions.Add(reaction);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ----------------------------------------------------
    // REMOVE REACTION
    // ----------------------------------------------------

    public async Task RemoveReactionAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == messageId,
                cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureActiveMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        var reaction = await _dbContext.MessageReactions
            .FirstOrDefaultAsync(
                x => x.MessageId == messageId &&
                     x.UserId == currentUserId,
                cancellationToken);

        if (reaction is null)
        {
            return;
        }

        _dbContext.MessageReactions.Remove(reaction);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ----------------------------------------------------
    // MARK MESSAGE AS READ
    // ----------------------------------------------------

    public async Task MarkMessageReadAsync(
        MarkMessageReadDto request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _dbContext.Messages
            .FirstOrDefaultAsync(
                x => x.Id == request.MessageId &&
                     x.DeletedAtUtc == null,
                cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureActiveMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (message.SenderId == currentUserId)
        {
            return;
        }

        var receipt = await _dbContext.MessageReceipts
            .FirstOrDefaultAsync(
                x => x.MessageId == request.MessageId &&
                     x.UserId == currentUserId,
                cancellationToken);

        if (receipt is null)
        {
            receipt = new MessageReceipt
            {
                Id = Guid.NewGuid(),
                MessageId = request.MessageId,
                UserId = currentUserId,
                Status = ReceiptStatus.Read,
                ReadAtUtc = DateTime.UtcNow
            };

            _dbContext.MessageReceipts.Add(receipt);
        }
        else
        {
            receipt.Status = ReceiptStatus.Read;
            receipt.ReadAtUtc ??= DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ----------------------------------------------------
    // HELPER METHODS
    // ----------------------------------------------------

    private async Task EnsureActiveMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var isMember = await _dbContext.ConversationMembers
            .AnyAsync(
                x => x.ConversationId == conversationId &&
                     x.UserId == userId &&
                     x.LeftAtUtc == null,
                cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenException(
                "You are not an active member of this conversation.");
        }
    }

    private static MessageResponseDto MapMessage(Message message)
    {
        return new MessageResponseDto(
            message.Id,
            message.ConversationId,
            message.SenderId,
            message.Type,
            message.Content,
            message.ReplyToMessageId,
            message.ForwardedFromMessageId,
            message.SentAtUtc,
            message.EditedAtUtc,
            message.DeletedAtUtc);
    }
}