using ewsip.application.Common;
using ewsip.application.DTOs;

namespace ewsip.application.Interfaces;

public interface IOrderService
{
    Task<AdminDashboardDto> GetDashboardAsync(int recentOrdersPageNumber = 1, int recentOrdersPageSize = 10, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResultDto<OrderListItemDto>> GetPagedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<OrderUpdateDto?> GetUpdateModelAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateAsync(OrderUpdateDto request, CancellationToken cancellationToken = default);
}
