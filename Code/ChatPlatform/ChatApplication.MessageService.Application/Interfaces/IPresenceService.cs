namespace ChatApplication.MessageService.Application.Interfaces;

public interface IPresenceService
{
    Task SetOnlineAsync(Guid userId, string connectionId, CancellationToken cancellationToken = default);

    Task SetOfflineAsync(Guid userId, string connectionId, CancellationToken cancellationToken = default);

    Task<bool> IsOnlineAsync(Guid userId,CancellationToken cancellationToken = default);
}
