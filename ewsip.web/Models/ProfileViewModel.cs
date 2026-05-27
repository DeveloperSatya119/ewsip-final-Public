using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class ProfileViewModel
{
    [Required] public string FullName { get; set; } = string.Empty;
    [Required, Phone] public string PhoneNumber { get; set; } = string.Empty;
    [EmailAddress] public string Email { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    [DataType(DataType.Password)] public string? NewPassword { get; set; }
    [DataType(DataType.Password), Compare(nameof(NewPassword))] public string? ConfirmPassword { get; set; }
}
