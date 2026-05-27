using ewsip.application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IOrderService _orderService;
    public DashboardController(IOrderService orderService) { _orderService = orderService; }
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await _orderService.GetDashboardAsync(1, 10, cancellationToken));
}
