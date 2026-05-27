using System.ComponentModel.DataAnnotations;

namespace ewsip.application.DTOs;

public class PaymentTypeEditDto
{
    public int Id { get; set; }
    [Required] public string Name { get; set; } = string.Empty;
    [Required] public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
