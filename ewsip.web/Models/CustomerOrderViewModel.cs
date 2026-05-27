namespace ewsip.web.Models;

public class CustomerOrderViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public string RefundMode { get; set; } = string.Empty;
    public string RefundUtrNumber { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
}
