using ChatApplication.MessageService.Application.Interfaces;

namespace ChatApplication.MessageService.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly MessageDbContext _dbContext;

    public UnitOfWork(MessageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
