namespace SalesService.Models
{
    public class StockUpdateRequest
    {
        public string ProductId { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Operation { get; set; } = "sale";
    }
}