namespace ewsip.application.DTOs;

public class AdminDashboardDto
{
    public int TotalOrders { get; set; }
    public int ActiveProducts { get; set; }
    public decimal Revenue { get; set; }
    public int PendingOrders { get; set; }
    public PagedResultDto<OrderListItemDto> RecentOrders { get; set; } = new();
}
