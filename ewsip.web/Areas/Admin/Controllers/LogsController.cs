using ewsip.application.DTOs;
using ewsip.domain.Entities;
using ewsip.infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class LogsController : Controller
{
    private readonly ApplicationDbContext _context;

    public LogsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? level = null, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 20;

        var query = _context.ApplicationLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(level))
        {
            query = query.Where(x => x.Level == level);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var logs = await query
            .OrderByDescending(x => x.CreatedOnUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        ViewBag.Level = level ?? string.Empty;
        return View(new PagedResultDto<ApplicationLog>
        {
            Items = logs,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        var logs = await _context.ApplicationLogs.ToListAsync(cancellationToken);
        _context.ApplicationLogs.RemoveRange(logs);
        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Logs cleared.";
        return RedirectToAction(nameof(Index));
    }
}
