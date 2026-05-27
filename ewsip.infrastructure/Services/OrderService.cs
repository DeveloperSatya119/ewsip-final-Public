using ewsip.application.Common;
using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.domain.Enums;
using ewsip.infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ewsip.infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _context;
    public OrderService(ApplicationDbContext context) { _context = context; }

    public async Task<AdminDashboardDto> GetDashboardAsync(int recentOrdersPageNumber = 1, int recentOrdersPageSize = 10, CancellationToken cancellationToken = default)
    {
        recentOrdersPageNumber = Math.Max(recentOrdersPageNumber, 1);
        recentOrdersPageSize = Math.Clamp(recentOrdersPageSize, 1, 50);
        var recentOrdersQuery = _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .OrderByDescending(x => x.CreatedOnUtc);
        var recentOrdersTotalCount = await recentOrdersQuery.CountAsync(cancellationToken);
        var recentOrders = await recentOrdersQuery
            .Skip((recentOrdersPageNumber - 1) * recentOrdersPageSize)
            .Take(recentOrdersPageSize)
            .Select(x => new OrderListItemDto
            {
                Id = x.Id, OrderNumber = x.OrderNumber, CustomerName = x.CustomerName, PhoneNumber = x.PhoneNumber,
                TotalAmount = x.TotalAmount, OrderStatus = x.Status.ToString(), PaymentStatus = x.PaymentStatus.ToString(),
                PaymentType = x.PaymentType!.Name, TrackingNumber = x.TrackingNumber, CreatedOnUtc = x.CreatedOnUtc
            })
            .ToListAsync(cancellationToken);

        return new AdminDashboardDto
        {
            TotalOrders = recentOrdersTotalCount,
            ActiveProducts = await _context.Products.CountAsync(x => x.IsActive, cancellationToken),
            Revenue = await _context.Orders.SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0,
            PendingOrders = await _context.Orders.CountAsync(x => x.Status == OrderStatus.Pending, cancellationToken),
            RecentOrders = new PagedResultDto<OrderListItemDto>
            {
                Items = recentOrders,
                PageNumber = recentOrdersPageNumber,
                PageSize = recentOrdersPageSize,
                TotalCount = recentOrdersTotalCount
            }
        };
    }

    public async Task<IReadOnlyList<OrderListItemDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _context.Orders.AsNoTracking().Include(x => x.PaymentType).OrderByDescending(x => x.CreatedOnUtc)
            .Select(x => new OrderListItemDto
            {
                Id = x.Id, OrderNumber = x.OrderNumber, CustomerName = x.CustomerName, PhoneNumber = x.PhoneNumber,
                TotalAmount = x.TotalAmount, OrderStatus = x.Status.ToString(), PaymentStatus = x.PaymentStatus.ToString(),
                PaymentType = x.PaymentType!.Name, TrackingNumber = x.TrackingNumber, CreatedOnUtc = x.CreatedOnUtc
            }).ToListAsync(cancellationToken);

    public async Task<PagedResultDto<OrderListItemDto>> GetPagedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = _context.Orders.AsNoTracking().Include(x => x.PaymentType).OrderByDescending(x => x.CreatedOnUtc);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new OrderListItemDto
            {
                Id = x.Id, OrderNumber = x.OrderNumber, CustomerName = x.CustomerName, PhoneNumber = x.PhoneNumber,
                TotalAmount = x.TotalAmount, OrderStatus = x.Status.ToString(), PaymentStatus = x.PaymentStatus.ToString(),
                PaymentType = x.PaymentType!.Name, TrackingNumber = x.TrackingNumber, CreatedOnUtc = x.CreatedOnUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<OrderListItemDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<OrderUpdateDto?> GetUpdateModelAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.Orders.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new OrderUpdateDto
            {
                Id = x.Id, OrderNumber = x.OrderNumber, Status = x.Status.ToString(), PaymentStatus = x.PaymentStatus.ToString(), TrackingNumber = x.TrackingNumber,
                RefundMode = x.RefundMode, RefundUtrNumber = x.RefundUtrNumber
            }).FirstOrDefaultAsync(cancellationToken);

    public async Task<OperationResult> UpdateAsync(OrderUpdateDto request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Orders.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (entity == null) return OperationResult.Failure("Order not found.");
        entity.Status = Enum.Parse<OrderStatus>(request.Status);
        entity.PaymentStatus = Enum.Parse<PaymentStatus>(request.PaymentStatus);
        entity.TrackingNumber = request.TrackingNumber;
        entity.RefundMode = request.RefundMode?.Trim() ?? string.Empty;
        entity.RefundUtrNumber = request.RefundUtrNumber?.Trim() ?? string.Empty;
        entity.ModifiedOnUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success("Order updated.");
    }
}
