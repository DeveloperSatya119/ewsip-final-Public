using ewsip.application.Common;
using ewsip.application.DTOs;

namespace ewsip.application.Interfaces;

public interface ICheckoutService
{
    Task<OperationResult<string>> CheckoutAsync(CheckoutRequestDto request, CancellationToken cancellationToken = default);
}
