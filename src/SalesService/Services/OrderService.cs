using SalesService.Data;
using SalesService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SalesService.Messaging;
using System.Text.Json;

namespace SalesService.Services
{
    public class OrderService : IOrderService
    {
        private readonly SalesDbContext _context;
        private readonly IStockService _stockService;
        private readonly ILogger<OrderService> _logger;
        private readonly IEventPublisher _eventPublisher;

        public OrderService(
            SalesDbContext context, 
            IStockService stockService,
            ILogger<OrderService> logger,
            IEventPublisher eventPublisher)
        {
            _context = context;
            _stockService = stockService;
            _logger = logger;
            _eventPublisher = eventPublisher;
        }

        public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            
            try
            {
                _logger.LogInformation($"Creating order for customer: {request.CustomerName}");

                // 1. VALIDAR ESTOQUE
                foreach (var item in request.Items)
                {
                    var stockAvailable = await _stockService.CheckStockAsync(item.ProductId, item.Quantity);
                    
                    if (!stockAvailable)
                    {
                        _logger.LogWarning($"Insufficient stock for product: {item.ProductId}");
                        throw new InvalidOperationException($"Insufficient stock for product {item.ProductId}");
                    }
                }

                // 2. CRIAR O PEDIDO
                var order = new Order
                {
                    CustomerName = request.CustomerName,
                    CustomerEmail = request.CustomerEmail,
                    OrderDate = DateTime.UtcNow,
                    Status = OrderStatus.Confirmed,
                    TotalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice),
                    Items = request.Items.Select(i => new OrderItem
                    {
                        ProductId = i.ProductId,
                        ProductName = i.ProductName,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice
                    }).ToList()
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // ✅ 3. PUBLICAR EVENTO NO RABBITMQ (ADICIONAR ESTA PARTE)
                try
                {
                    var orderEvent = new OrderEvent
                    {
                        EventType = "order_created",
                        OrderData = new OrderData
                        {
                            OrderId = order.Id,
                            CustomerName = order.CustomerName,
                            TotalPrice = order.TotalAmount,
                            Status = order.Status.ToString(),
                            Items = order.Items.Select(i => new OrderItemData
                            {
                                ProductId = i.ProductId,
                                Quantity = i.Quantity, // Quantidade positiva
                                UnitPrice = i.UnitPrice
                            }).ToList()
                        },
                        Timestamp = DateTime.UtcNow
                    };

                    var success = await _eventPublisher.PublishOrderEventAsync(orderEvent);
                    
                    if (success)
                    {
                        _logger.LogInformation($"📨 Evento de pedido publicado no RabbitMQ: Order {order.Id}");
                    }
                    else
                    {
                        _logger.LogError($"❌ Falha ao publicar evento RabbitMQ para pedido: {order.Id}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"❌ Erro ao publicar evento RabbitMQ para pedido: {order.Id}");
                    // Não lançar exceção - continuar com o processo mesmo se RabbitMQ falhar
                }

                // 4. ATUALIZAR ESTOQUE VIA HTTP (fallback)
                foreach (var item in request.Items)
                {
                    await _stockService.UpdateStockAsync(item.ProductId, -item.Quantity);
                }

                await transaction.CommitAsync();
                _logger.LogInformation($"✅ Pedido criado com sucesso: {order.Id}");
                return order;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Order?> GetOrderAsync(int id)
        {
            return await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<List<Order>> GetOrdersAsync()
        {
            return await _context.Orders
                .Include(o => o.Items)
                .ToListAsync();
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _context.SaveChangesAsync();
                return true;
            }
            return false;
        }
    }
}