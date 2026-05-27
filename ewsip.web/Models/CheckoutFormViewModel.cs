using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class CheckoutFormViewModel
{
    [Required] public string CustomerName { get; set; } = string.Empty;
    [Required, Phone] public string PhoneNumber { get; set; } = string.Empty;
    [EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PostalCode { get; set; } = string.Empty;
    public string? Notes { get; set; }
    [DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    [Required] public int PaymentTypeId { get; set; }
    public List<CartLineViewModel> CartItems { get; set; } = new();
}
