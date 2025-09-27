using System.ComponentModel.DataAnnotations;

namespace SalesService.Models
{
    public class CreateOrderRequest
    {
        [Required]
        public string CustomerId { get; set; } = string.Empty;
        
        [Required]
        public string CustomerName { get; set; } = string.Empty;
        
        [Required]
        [EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;
        
        [Required]
        [MinLength(1, ErrorMessage = "O pedido deve ter pelo menos 1 item")]
        public List<OrderItemRequest> Items { get; set; } = new List<OrderItemRequest>();
    }

    public class OrderItemRequest
    {
        [Required]
        public string ProductId { get; set; } = string.Empty;
        
        [Required]
        public string ProductName { get; set; } = string.Empty;
        
        [Range(1, 1000, ErrorMessage = "A quantidade deve ser entre 1 e 1000")]
        public int Quantity { get; set; }
        
        [Range(0.01, 100000, ErrorMessage = "O preço deve ser entre 0.01 e 100000")]
        public decimal UnitPrice { get; set; }
    }
}