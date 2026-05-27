using ewsip.application.Common;
using ewsip.application.DTOs;

namespace ewsip.application.Interfaces;

public interface IPaymentTypeService
{
    Task<IReadOnlyList<PaymentTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PaymentTypeEditDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveAsync(PaymentTypeEditDto request, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
