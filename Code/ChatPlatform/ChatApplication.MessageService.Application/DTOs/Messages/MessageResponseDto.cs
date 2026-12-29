using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Application.DTOs.Messages;

public sealed record MessageResponseDto(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    MessageType Type,
    string? Content,
    Guid? ReplyToMessageId,
    Guid? ForwardedFromMessageId,
    DateTime SentAtUtc,
    DateTime? EditedAtUtc,
    DateTime? DeletedAtUtc
);