using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SalesService.Models;
using SalesService.Services;

namespace SalesService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
        {
            try
            {
                var order = await _orderService.CreateOrderAsync(request);
                return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("Insufficient stock"))
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrder(int id)
        {
            var order = await _orderService.GetOrderAsync(id);
            if (order == null) return NotFound();

            return Ok(order);
        }

        // ✅ ADICIONAR ESTE ENDPOINT - STATUS DO PEDIDO
        [HttpGet("{id}/status")]
        public async Task<IActionResult> GetOrderStatus(int id)
        {
            try
            {
                var order = await _orderService.GetOrderAsync(id);
                if (order == null) 
                {
                    return NotFound(new { message = $"Order {id} not found" });
                }

                return Ok(new 
                {
                    orderId = order.Id,
                    status = order.Status.ToString(),
                    createdAt = order.OrderDate,
                    customerName = order.CustomerName,
                    totalAmount = order.TotalAmount,
                    itemsCount = order.Items.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting status for order {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // ✅ ADICIONAR ESTE ENDPOINT - PEDIDOS POR CLIENTE
        [HttpGet("customer/{customerEmail}")]
        public async Task<IActionResult> GetCustomerOrders(string customerEmail)
        {
            try
            {
                var orders = await _orderService.GetOrdersAsync();
                var customerOrders = orders.Where(o => o.CustomerEmail == customerEmail).ToList();
                
                return Ok(customerOrders.Select(o => new 
                {
                    orderId = o.Id,
                    status = o.Status.ToString(),
                    createdAt = o.OrderDate,
                    totalAmount = o.TotalAmount,
                    itemsCount = o.Items.Count,
                    customerEmail = o.CustomerEmail
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting orders for customer {customerEmail}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetOrders()
        {
            var orders = await _orderService.GetOrdersAsync();
            return Ok(orders);
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus status)
        {
            var success = await _orderService.UpdateOrderStatusAsync(id, status);
            if (!success) return NotFound();

            return Ok(new { message = "Order status updated" });
        }
    }
}