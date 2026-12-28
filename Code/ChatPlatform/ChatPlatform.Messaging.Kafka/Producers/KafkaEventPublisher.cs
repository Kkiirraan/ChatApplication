using ChatPlatform.Messaging.Abstractions;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;

namespace ChatPlatform.Messaging.Kafka.Producers;

public sealed class KafkaEventPublisher : IEventPublisher
{
    private readonly IProducer<string, string> _producer;
    public KafkaEventPublisher(IConfiguration configuration)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:bootstrapServers"],
            ClientId = "ChatApplication.AuthenticationService",
            Acks = Acks.All,
            EnableIdempotence = true,
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync<T>(string topic, string key, T eventData, CancellationToken cancellationToken = default)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = System.Text.Json.JsonSerializer.Serialize(eventData)
        };

        await _producer.ProduceAsync(topic, message, cancellationToken);
    }
}
