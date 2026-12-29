using ChatApplication.MessageService.Application.DTOs.Conversations;

namespace ChatApplication.MessageService.Application.Interfaces;

public interface IConversationService
{
    Task<ConversationResponseDto> CreateGroupAsync(CreateGroupConversationDto request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConversationResponseDto>> GetMyConversationsAsync(CancellationToken cancellationToken = default);

    Task<ConversationResponseDto> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    Task AddMemberAsync(Guid conversationId, AddConversationMemberDto request, CancellationToken cancellationToken = default);

    Task RemoveMemberAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default);

    Task LeaveConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);
}
