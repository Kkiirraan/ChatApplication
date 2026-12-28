namespace ChatPlatform.Messaging.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(string topic, string key, T eventData, CancellationToken cancellationToken = default);
}
