using ewsip.application.DTOs;
using ewsip.infrastructure.Identity;
using ewsip.web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CustomersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int pageNumber = 1, int pageSize = 10)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var customers = (await _userManager.GetUsersInRoleAsync("Customer"))
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.PhoneNumber)
            .ToList();
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        var adminIds = admins.Select(x => x.Id).ToHashSet();
        customers = customers.Where(x => !adminIds.Contains(x.Id)).ToList();

        var model = new PagedResultDto<CustomerListItemViewModel>
        {
            Items = customers
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new CustomerListItemViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    PhoneNumber = x.PhoneNumber ?? x.UserName ?? string.Empty,
                    Email = x.Email ?? string.Empty,
                    RegisteredOnUtc = x.RegisteredOnUtc
                })
                .ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = customers.Count
        };

        return View(model);
    }
}
