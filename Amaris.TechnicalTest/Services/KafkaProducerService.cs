using Confluent.Kafka;
using Newtonsoft.Json;

namespace Amaris.TechnicalTest.Services;

public class KafkaProducerService : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic = "purchase-orders";

    public KafkaProducerService()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = "localhost:9092",
            ClientId = "purchase-order-producer"
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task<bool> PublishOrderAsync<T>(T order)
    {
        try
        {
            var json = JsonConvert.SerializeObject(order);
            var message = new Message<string, string>
            {
                Key = Guid.NewGuid().ToString(),
                Value = json
            };

            var result = await _producer.ProduceAsync(_topic, message);
            return result.Status == PersistenceStatus.Persisted;
        }
        catch (ProduceException<string, string> ex)
        {
            Console.WriteLine($"Error producing message: {ex.Error.Reason}");
            return false;
        }
    }

    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(10));
        _producer?.Dispose();
    }
}
