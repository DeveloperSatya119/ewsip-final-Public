namespace ewsip.web.Models;

public class CustomerOrderDetailsViewModel : CustomerOrderViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public List<CustomerOrderItemViewModel> Items { get; set; } = new();
}

public class CustomerOrderItemViewModel
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSize { get; set; } = string.Empty;
    public bool IsReturnable { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public bool CanReview { get; set; }
    public string ReviewStatus { get; set; } = string.Empty;
    public int? ReviewRating { get; set; }
    public string ReviewText { get; set; } = string.Empty;
}
