using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class CustomerAddressViewModel
{
    public int Id { get; set; }
    [Required] public string Label { get; set; } = string.Empty;
    [Required] public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PostalCode { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
