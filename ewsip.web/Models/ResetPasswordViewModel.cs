using System.ComponentModel.DataAnnotations;

namespace ewsip.web.Models;

public class ResetPasswordViewModel
{
    [Required, Phone] public string PhoneNumber { get; set; } = string.Empty;
    public bool IsPhoneValidated { get; set; }
    public bool IsOtpSent { get; set; }
    public bool IsOtpValidated { get; set; }
    public string VerificationId { get; set; } = string.Empty;
    public string OtpCode { get; set; } = string.Empty;
    [DataType(DataType.Password)] public string NewPassword { get; set; } = string.Empty;
    [DataType(DataType.Password), Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = string.Empty;
}
