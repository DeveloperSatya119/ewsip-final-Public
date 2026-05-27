using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class LoginViewModel
{
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
}
