using ChatApplication.MessageService.Application.DTOs.Messages;

namespace ChatApplication.MessageService.Application.Interfaces;

public interface IMessageService
{
    Task<MessageResponseDto> SendMessageAsync(
       SendMessageDto request,
       CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MessageResponseDto>> GetMessagesAsync(
        Guid conversationId,
        DateTime? beforeSentAtUtc = null,
        Guid? beforeMessageId = null,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    Task<MessageResponseDto> EditMessageAsync(
        Guid messageId,
        EditMessageDto request,
        CancellationToken cancellationToken = default);

    Task DeleteMessageAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);

    Task<MessageResponseDto> ForwardMessageAsync(
        ForwardMessageDto request,
        CancellationToken cancellationToken = default);

    Task AddReactionAsync(
        AddReactionDto request,
        CancellationToken cancellationToken = default);

    Task RemoveReactionAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);

    Task MarkMessageReadAsync(
        MarkMessageReadDto request,
        CancellationToken cancellationToken = default);
}
