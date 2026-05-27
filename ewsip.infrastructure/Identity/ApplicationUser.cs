using Microsoft.AspNetCore.Identity;

namespace ewsip.infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime RegisteredOnUtc { get; set; } = DateTime.UtcNow;
}
