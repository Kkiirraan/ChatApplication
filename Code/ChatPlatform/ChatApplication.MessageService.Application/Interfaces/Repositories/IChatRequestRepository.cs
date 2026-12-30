using ChatApplication.MessageService.Domain.Entities;

namespace ChatApplication.MessageService.Application.Interfaces.Repositories;

public interface IChatRequestRepository
{
    Task<bool> ExistsPendingRequestAsync(
        Guid senderId,
        Guid receiverId,
        CancellationToken cancellationToken);

    Task<bool> HasDirectConversationAsync(
        Guid user1Id,
        Guid user2Id,
        CancellationToken cancellationToken);

    Task<ChatRequest?> GetByIdAsync(
        Guid requestId,
        CancellationToken cancellationToken);

    Task<List<ChatRequest>> GetPendingRequestsAsync(
        Guid receiverId,
        CancellationToken cancellationToken);

    void Add(ChatRequest request);
}