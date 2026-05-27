using ewsip.application.DTOs;
using ewsip.domain.Entities;
using ewsip.domain.Enums;
using ewsip.infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 10;

        var query = _context.ProductReviews.AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.Order)
            .Where(x => x.Status == ReviewStatus.Pending);

        var totalCount = await query.CountAsync(cancellationToken);
        var reviews = await query
            .OrderByDescending(x => x.CreatedOnUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return View(new PagedResultDto<ProductReview>
        {
            Items = reviews,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var review = await _context.ProductReviews.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (review == null) return NotFound();

        review.Status = ReviewStatus.Approved;
        review.ModifiedOnUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Review approved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, CancellationToken cancellationToken)
    {
        var review = await _context.ProductReviews.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (review == null) return NotFound();

        review.Status = ReviewStatus.Rejected;
        review.ModifiedOnUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Review rejected.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await _context.ProductReviews.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (review == null) return NotFound();

        _context.ProductReviews.Remove(review);
        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Index));
    }
}
