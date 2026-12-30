using ChatApplication.MessageService.Domain.Entities;

namespace ChatApplication.MessageService.Application.Interfaces.Repositories;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken);

    Task<List<Conversation>> GetUserConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> IsMemberAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<ConversationMember?> GetMembershipAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<int> GetActiveAdminCountAsync(
        Guid conversationId,
        CancellationToken cancellationToken);

    void AddConversation(Conversation conversation);

    void AddMember(ConversationMember member);
}