using ChatApplication.MessageService.Domain.Enums;

namespace ChatApplication.MessageService.Application.DTOs.Messages;

public sealed record SendMessageDto(
    Guid ConversationId,
    MessageType Type,
    string? Content,
    Guid? ReplyToMessageId
);