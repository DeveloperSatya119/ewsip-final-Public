using ewsip.domain.Common;

namespace ewsip.domain.Entities;

public class CustomerProductMessage : BaseEntity
{
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int OrderItemId { get; set; }
    public OrderItem? OrderItem { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string ApplicationUserId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "New";
}
