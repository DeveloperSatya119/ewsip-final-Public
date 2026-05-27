namespace ewsip.application.Interfaces;

public interface IOtpService
{
    Task<bool> SendOtpAsync(string phoneNumber, CancellationToken cancellationToken = default);
}
