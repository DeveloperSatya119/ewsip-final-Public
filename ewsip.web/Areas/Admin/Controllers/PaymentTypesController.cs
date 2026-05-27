using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PaymentTypesController : Controller
{
    private readonly IPaymentTypeService _paymentTypeService;
    public PaymentTypesController(IPaymentTypeService paymentTypeService) { _paymentTypeService = paymentTypeService; }
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await _paymentTypeService.GetAllAsync(cancellationToken));
    public IActionResult Create() => View("Edit", new PaymentTypeEditDto());
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken) { var model = await _paymentTypeService.GetByIdAsync(id, cancellationToken); return model == null ? NotFound() : View(model); }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PaymentTypeEditDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await _paymentTypeService.SaveAsync(model, cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Message); return View(model); }
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        TempData["Success"] = (await _paymentTypeService.DeleteAsync(id, cancellationToken)).Message;
        return RedirectToAction(nameof(Index));
    }
}
