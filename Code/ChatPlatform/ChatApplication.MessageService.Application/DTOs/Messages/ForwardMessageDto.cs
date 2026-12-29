namespace ChatApplication.MessageService.Application.DTOs.Messages;

public sealed record ForwardMessageDto(
    Guid OriginalMessageId,
    Guid TargetConversationId
);