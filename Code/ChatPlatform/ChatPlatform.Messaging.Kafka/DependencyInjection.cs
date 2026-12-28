using ChatPlatform.Messaging.Abstractions;
using ChatPlatform.Messaging.Kafka.Producers;
using Microsoft.Extensions.DependencyInjection;

namespace ChatPlatform.Messaging.Kafka;

public static class DependencyInjection
{
    public static IServiceCollection AddKafkaMessaging(this IServiceCollection services)
    {
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        return services;
    }
}
