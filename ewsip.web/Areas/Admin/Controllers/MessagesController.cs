using ewsip.infrastructure.Persistence;
using ewsip.application.DTOs;
using ewsip.domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class MessagesController : Controller
{
    private readonly ApplicationDbContext _context;

    public MessagesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 10;

        var query = _context.CustomerProductMessages.AsNoTracking()
            .Include(x => x.Order)
            .Include(x => x.Product)
            .Where(x => !((x.RequestType == "Cancel" || x.RequestType == "Return") &&
                          x.Order != null &&
                          x.Order.PaymentStatus == PaymentStatus.Refunded));

        var totalCount = await query.CountAsync(cancellationToken);
        var messages = await query
            .OrderByDescending(x => x.CreatedOnUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return View(new PagedResultDto<ewsip.domain.Entities.CustomerProductMessage>
        {
            Items = messages,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearAll(CancellationToken cancellationToken)
    {
        var messages = await _context.CustomerProductMessages.ToListAsync(cancellationToken);
        _context.CustomerProductMessages.RemoveRange(messages);
        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Customer messages cleared.";
        return RedirectToAction(nameof(Index));
    }
}
