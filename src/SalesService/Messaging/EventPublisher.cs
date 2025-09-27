using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SalesService.Messaging
{
    public class EventPublisher : IEventPublisher
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly ILogger<EventPublisher> _logger;

        public EventPublisher(string hostName, string userName, string password, ILogger<EventPublisher> logger)
        {
            _logger = logger;
            
            var factory = new ConnectionFactory
            {
                HostName = hostName,
                UserName = userName,
                Password = password,
                Port = 5672
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            
            _channel.ExchangeDeclare("order_exchange", ExchangeType.Direct, durable: true);
        }

        public bool PublishOrderEvent(object orderEvent)
        {
            try
            {
                var message = JsonSerializer.Serialize(orderEvent);
                var body = Encoding.UTF8.GetBytes(message);

                _channel.BasicPublish(
                    exchange: "order_exchange",
                    routingKey: "order_created",
                    basicProperties: null,
                    body: body);

                _logger.LogInformation("Event published to RabbitMQ");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing event to RabbitMQ");
                return false;
            }
        }

        public Task<bool> PublishOrderEventAsync(object orderEvent)
        {
            return Task.FromResult(PublishOrderEvent(orderEvent));
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
        }
    }
}