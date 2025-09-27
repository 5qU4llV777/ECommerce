using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CatalogService.Data;
using CatalogService.Models;

namespace CatalogService.Messaging
{
    public class ProductEventConsumer : BackgroundService
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ProductEventConsumer> _logger;

        public ProductEventConsumer(IServiceProvider serviceProvider, ILogger<ProductEventConsumer> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            
            var factory = new ConnectionFactory
            {
                HostName = "rabbitmq",
                UserName = "guest",
                Password = "guest",
                Port = 5672
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            
            _channel.ExchangeDeclare("order_exchange", ExchangeType.Direct, durable: true);
            _channel.QueueDeclare(
                queue: "order_events",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);
                
            _channel.QueueBind("order_events", "order_exchange", "order_created");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            stoppingToken.ThrowIfCancellationRequested();

            var consumer = new EventingBasicConsumer(_channel);
            
            consumer.Received += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    
                    _logger.LogInformation($"📥 Mensagem recebida: {message}");
                    
                    await ProcessOrderMessage(message);
                    
                    _channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erro ao processar mensagem");
                    _channel.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            _channel.BasicConsume(
                queue: "order_events",
                autoAck: false,
                consumer: consumer);
            
            _logger.LogInformation("✅ Aguardando mensagens de pedidos na fila 'order_events'...");

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        private async Task ProcessOrderMessage(string message)
        {
            try
            {
                var orderEvent = JsonSerializer.Deserialize<OrderEvent>(message);
                
                // ✅ CORREÇÃO: Verifique a estrutura correta do OrderEvent
                if (orderEvent == null || orderEvent.OrderData == null || orderEvent.OrderData.Items == null)
                {
                    _logger.LogWarning("⚠️ Mensagem de pedido inválida ou estrutura incorreta");
                    return;
                }

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                // ✅ CORREÇÃO: Acesse orderEvent.OrderData.Items
                foreach (var item in orderEvent.OrderData.Items)
                {
                    // Converta ProductId de string para int
                    if (int.TryParse(item.ProductId, out int productId))
                    {
                        var product = await context.Products.FindAsync(productId);
                        if (product != null)
                        {
                            // ✅ SUBTRAIR estoque para vendas
                            product.Stock -= item.Quantity;
                            _logger.LogInformation($"📦 Estoque atualizado via RabbitMQ: {product.Name} → {product.Stock} unidades (venda: -{item.Quantity})");
                        }
                        else
                        {
                            _logger.LogWarning($"⚠️ Produto {item.ProductId} não encontrado para atualização de estoque");
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"⚠️ ProductId inválido: {item.ProductId}");
                    }
                }

                await context.SaveChangesAsync();
                _logger.LogInformation($"✅ Estoque atualizado via RabbitMQ para pedido {orderEvent.OrderData.OrderId}");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "❌ Erro ao desserializar mensagem JSON");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao processar mensagem de pedido do RabbitMQ");
            }
        }

        public override void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            base.Dispose();
        }
    }
}