using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.infrastructure.Persistence;
using ewsip.web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly IOrderService _orderService;
    private readonly ApplicationDbContext _context;
    private readonly SimpleInvoicePdfService _invoicePdfService;
    public OrdersController(IOrderService orderService, ApplicationDbContext context, SimpleInvoicePdfService invoicePdfService) { _orderService = orderService; _context = context; _invoicePdfService = invoicePdfService; }
    public async Task<IActionResult> Index(int pageNumber = 1, CancellationToken cancellationToken = default) =>
        View(await _orderService.GetPagedAsync(pageNumber, 10, cancellationToken));

    public async Task<IActionResult> Invoice(int id, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order == null) return NotFound();

        var pdf = _invoicePdfService.CreateInvoice(order);
        return File(pdf, "application/pdf", $"invoice-{order.OrderNumber}.pdf");
    }
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await _orderService.GetUpdateModelAsync(id, cancellationToken);
        if (model == null) return NotFound();

        ViewBag.CustomerMessages = await _context.CustomerProductMessages.AsNoTracking()
            .Include(x => x.Product)
            .Where(x => x.OrderId == id)
            .OrderByDescending(x => x.CreatedOnUtc)
            .ToListAsync(cancellationToken);

        var newMessages = await _context.CustomerProductMessages
            .Where(x => x.OrderId == id && x.Status == "New")
            .ToListAsync(cancellationToken);
        foreach (var message in newMessages)
        {
            message.Status = "Viewed";
            message.ModifiedOnUtc = DateTime.UtcNow;
        }

        if (newMessages.Count > 0) await _context.SaveChangesAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(OrderUpdateDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await _orderService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Message); return View(model); }
        if (string.Equals(model.PaymentStatus, ewsip.domain.Enums.PaymentStatus.Refunded.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            var resolvedMessages = await _context.CustomerProductMessages
                .Where(x => x.OrderId == model.Id && (x.RequestType == "Cancel" || x.RequestType == "Return"))
                .ToListAsync(cancellationToken);
            _context.CustomerProductMessages.RemoveRange(resolvedMessages);
            await _context.SaveChangesAsync(cancellationToken);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
