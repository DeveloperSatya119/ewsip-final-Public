using ewsip.application.Interfaces;

namespace ewsip.infrastructure.Services;

public class DummyOtpService : IOtpService
{
    public Task<bool> SendOtpAsync(string phoneNumber, CancellationToken cancellationToken = default) => Task.FromResult(true);
}
