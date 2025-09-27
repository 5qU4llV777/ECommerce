using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CatalogService.Messaging;
using CatalogService.Models;

namespace CatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IEventPublisher _eventPublisher;

        public OrdersController(IEventPublisher eventPublisher)
        {
            _eventPublisher = eventPublisher;
        }

        [HttpPost]
        [Authorize(Roles = "User,Admin")]
        public IActionResult CreateOrder([FromBody] Order order)
        {
            try
            {
                // Aqui você salvaria o pedido no banco de dados
                order.Id = new Random().Next(1000, 9999);
                
                // Publica o evento
              // Linha ~30 - CORRIGIR:
var orderEvent = new OrderEvent
{
    EventType = "created", 
    OrderData = new OrderData // ✅ Mude Order para OrderData
    {
        OrderId = order.Id,
        CustomerName = order.CustomerName,
        TotalPrice = order.TotalPrice,
        Status = order.Status.ToString(),
        Items = order.Items.Select(i => new OrderItemData // ✅ Mude OrderItem para OrderItemData
        {
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    }
};

// Linha ~33 - CORRIGIR:
var success = _eventPublisher.PublishOrderEvent(orderEvent);

                
                
                if (success)
                {
                    return Ok(new { 
                        message = "Pedido criado com sucesso", 
                        orderId = order.Id 
                    });
                }
                else
                {
                    return StatusCode(500, "Erro ao processar pedido");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erro: {ex.Message}");
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult GetOrders()
        {
            return Ok(new { message = "Lista de pedidos" });
        }
    }
}