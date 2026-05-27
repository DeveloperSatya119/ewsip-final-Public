using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class CartLineViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSize { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable => StockQuantity > 0 && Quantity <= StockQuantity;
    [Range(1, 99)] public int Quantity { get; set; } = 1;
    public decimal TotalPrice => UnitPrice * Quantity;
}
