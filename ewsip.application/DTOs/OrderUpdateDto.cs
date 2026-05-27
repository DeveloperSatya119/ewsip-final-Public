using System.ComponentModel.DataAnnotations;

namespace ewsip.application.DTOs;

public class OrderUpdateDto
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    [Required] public string Status { get; set; } = string.Empty;
    [Required] public string PaymentStatus { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public string? RefundMode { get; set; }
    public string? RefundUtrNumber { get; set; }
}
