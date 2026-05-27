using ewsip.domain.Common;

namespace ewsip.domain.Entities;

public class CustomerAddress : BaseEntity
{
    public string ApplicationUserId { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
