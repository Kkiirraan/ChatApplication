using ChatApplication.MessageService.Application.Interfaces.Repositories;
using ChatApplication.MessageService.Domain.Entities;
using ChatApplication.MessageService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.MessageService.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly MessageDbContext _dbContext;

    public UserRepository(MessageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ChatUser>> SearchUsersAsync(
        string searchTerm,
        Guid currentUserId,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return _dbContext.ChatUsers
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                user.Id != currentUserId &&
                user.Username.Contains(searchTerm))
            .OrderBy(user => user.Username)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<ChatUser?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ChatUsers
            .FirstOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    }

    public Task<List<ChatUser>> GetByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();

        return _dbContext.ChatUsers
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken);
    }
}
