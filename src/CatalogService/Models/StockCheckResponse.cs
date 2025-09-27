namespace CatalogService.Models
{
    public class StockCheckResponse
    {
        public bool IsAvailable { get; set; }
        public int CurrentStock { get; set; }
        public int RequestedQuantity { get; set; }
        public string Message { get; set; } = string.Empty; // ✅ Valor padrão
    }
}