using ewsip.application.DTOs;

namespace ewsip.web.Models;

public class StoreIndexViewModel
{
    public IReadOnlyList<ProductDto> Products { get; set; } = [];
    public IReadOnlyList<PaymentTypeDto> PaymentTypes { get; set; } = [];
    public CheckoutFormViewModel Checkout { get; set; } = new();
    public int CartCount { get; set; }
}
