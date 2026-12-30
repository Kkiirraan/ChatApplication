using ChatApplication.MessageService.Domain.Entities;

namespace ChatApplication.MessageService.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<List<ChatUser>> SearchUsersAsync(
        string searchTerm,
        Guid currentUserId,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ChatUser?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<List<ChatUser>> GetByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken);
}