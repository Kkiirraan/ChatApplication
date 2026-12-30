using ChatApplication.MessageService.Application.DTOs.Messages;
using ChatApplication.MessageService.Application.Exceptions;
using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Application.Services;

public sealed class MessageService : IMessageService
{
    private readonly IMessageRepository _messageRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public MessageService(
        IMessageRepository messageRepository,
        IConversationRepository conversationRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _messageRepository = messageRepository;
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<MessageResponseDto> SendMessageAsync(
        SendMessageDto request,
        CancellationToken cancellationToken)
    {
        var senderId = _currentUserService.UserId;

        await EnsureMemberAsync(
            request.ConversationId,
            senderId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BusinessException("Message content is required.");
        }

        if (request.Content.Length > 1_000_000)
        {
            throw new BusinessException(
                "Message content cannot exceed 1,000,000 characters.");
        }

        if (request.ReplyToMessageId.HasValue)
        {
            var replyTarget = await _messageRepository.GetReplyTargetAsync(
                request.ReplyToMessageId.Value,
                cancellationToken);

            if (replyTarget is null ||
                replyTarget.ConversationId != request.ConversationId ||
                replyTarget.DeletedAtUtc is not null)
            {
                throw new BusinessException(
                    "The message you are replying to is invalid.");
            }
        }

        var now = DateTime.UtcNow;

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = request.ConversationId,
            SenderId = senderId,
            Type = request.Type,
            Content = request.Content,
            ReplyToMessageId = request.ReplyToMessageId,
            SentAtUtc = now
        };

        _messageRepository.Add(message);

        var conversation = await _conversationRepository.GetByIdAsync(
            request.ConversationId,
            cancellationToken);

        if (conversation is null)
        {
            throw new NotFoundException("Conversation was not found.");
        }

        conversation.UpdatedAtUtc = now;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(message);
    }

    public async Task<List<MessageResponseDto>> GetMessagesAsync(
        Guid conversationId,
        DateTime? beforeSentAtUtc,
        Guid? beforeMessageId,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        await EnsureMemberAsync(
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
                "Both pagination cursor values must be supplied together.");
        }

        var messages = await _messageRepository.GetMessagesAsync(
            conversationId,
            beforeSentAtUtc,
            beforeMessageId,
            pageSize,
            cancellationToken);

        return messages.Select(MapToResponse).ToList();
    }

    public async Task<MessageResponseDto> EditMessageAsync(
        Guid messageId,
        EditMessageDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _messageRepository.GetByIdAsync(
            messageId,
            cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (message.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "You can only edit your own messages.");
        }

        if (message.DeletedAtUtc is not null)
        {
            throw new BusinessException(
                "A deleted message cannot be edited.");
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new BusinessException(
                "Message content cannot be empty.");
        }

        if (request.Content.Length > 1_000_000)
        {
            throw new BusinessException(
                "Message content cannot exceed 1,000,000 characters.");
        }

        message.Content = request.Content;
        message.EditedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(message);
    }

    public async Task DeleteMessageAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _messageRepository.GetByIdAsync(
            messageId,
            cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (message.SenderId != currentUserId)
        {
            throw new ForbiddenException(
                "You can only delete your own messages.");
        }

        if (message.DeletedAtUtc is not null)
        {
            throw new BusinessException("Message is already deleted.");
        }

        // Soft delete: retain the message record.
        message.Content = null;
        message.DeletedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<MessageResponseDto> ForwardMessageAsync(
        ForwardMessageDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var originalMessage = await _messageRepository.GetByIdAsync(
            request.OriginalMessageId,
            cancellationToken);

        if (originalMessage is null ||
            originalMessage.DeletedAtUtc is not null)
        {
            throw new NotFoundException(
                "Original message was not found.");
        }

        await EnsureMemberAsync(
            originalMessage.ConversationId,
            currentUserId,
            cancellationToken);

        await EnsureMemberAsync(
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

        _messageRepository.Add(forwardedMessage);

        var targetConversation =
            await _conversationRepository.GetByIdAsync(
                request.TargetConversationId,
                cancellationToken);

        if (targetConversation is null)
        {
            throw new NotFoundException(
                "Target conversation was not found.");
        }

        targetConversation.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(forwardedMessage);
    }

    public async Task AddReactionAsync(
        AddReactionDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _messageRepository.GetByIdAsync(
            request.MessageId,
            cancellationToken);

        if (message is null ||
            message.DeletedAtUtc is not null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ReactionType) ||
            request.ReactionType.Length > 32)
        {
            throw new BusinessException(
                "Reaction must contain between 1 and 32 characters.");
        }

        var reaction = await _messageRepository.GetReactionAsync(
            request.MessageId,
            currentUserId,
            cancellationToken);

        if (reaction is null)
        {
            _messageRepository.AddReaction(new MessageReaction
            {
                Id = Guid.NewGuid(),
                MessageId = request.MessageId,
                UserId = currentUserId,
                ReactionType = request.ReactionType.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            reaction.ReactionType = request.ReactionType.Trim();
            reaction.CreatedAtUtc = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveReactionAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _messageRepository.GetByIdAsync(
            messageId,
            cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        var reaction = await _messageRepository.GetReactionAsync(
            messageId,
            currentUserId,
            cancellationToken);

        if (reaction is null)
        {
            throw new NotFoundException("Reaction was not found.");
        }

        _messageRepository.RemoveReaction(reaction);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkMessageReadAsync(
        MarkMessageReadDto request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;

        var message = await _messageRepository.GetByIdAsync(
            request.MessageId,
            cancellationToken);

        if (message is null)
        {
            throw new NotFoundException("Message was not found.");
        }

        await EnsureMemberAsync(
            message.ConversationId,
            currentUserId,
            cancellationToken);

        // A sender does not need a receipt for their own message.
        if (message.SenderId == currentUserId)
        {
            return;
        }

        var receipt = await _messageRepository.GetReceiptAsync(
            request.MessageId,
            currentUserId,
            cancellationToken);

        if (receipt is null)
        {
            receipt = new MessageReceipt
            {
                Id = Guid.NewGuid(),
                MessageId = request.MessageId,
                UserId = currentUserId,
                Status = ReceiptStatus.Read,
                DeliveredAtUtc = DateTime.UtcNow,
                ReadAtUtc = DateTime.UtcNow
            };

            _messageRepository.AddReceipt(receipt);
        }
        else
        {
            receipt.Status = ReceiptStatus.Read;
            receipt.DeliveredAtUtc ??= DateTime.UtcNow;
            receipt.ReadAtUtc ??= DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var isMember = await _conversationRepository.IsMemberAsync(
            conversationId,
            userId,
            cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenException(
                "You are not an active member of this conversation.");
        }
    }

    private static MessageResponseDto MapToResponse(Message message)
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