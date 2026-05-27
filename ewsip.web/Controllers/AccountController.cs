using ewsip.infrastructure.Identity;
using ewsip.infrastructure.Persistence;
using ewsip.domain.Entities;
using ewsip.domain.Enums;
using ewsip.web.Models;
using ewsip.web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly MessageCentralOtpService _otpService;

    public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, ApplicationDbContext context, MessageCentralOtpService otpService)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
        _otpService = otpService;
    }

    [HttpGet] public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.FindByNameAsync(model.PhoneNumber);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid phone number or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, true, false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid phone number or password.");
            return View(model);
        }

        return await _userManager.IsInRoleAsync(user, "Admin")
            ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
            : RedirectToAction("Index", "Store");
    }

    [HttpGet] public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new ApplicationUser
        {
            FullName = model.FullName,
            UserName = model.PhoneNumber,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            RegisteredOnUtc = DateTime.UtcNow
        };
        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Customer");
        TempData["Success"] = "Registration completed. You can log in now.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet] public IActionResult ResetPassword() => View(new ResetPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, string command, CancellationToken cancellationToken)
    {
        ClearResetPasswordModelState(command);

        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "Phone number is required.");
            return View(model);
        }

        var phoneNumber = model.PhoneNumber.Trim();
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber || x.UserName == phoneNumber, cancellationToken);
        if (user == null)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "Mobile number not found.");
            return View(model);
        }

        model.PhoneNumber = phoneNumber;

        if (command == "ValidateMobile")
        {
            model.IsPhoneValidated = true;
            TempData["Success"] = "Mobile number verified. Send OTP to continue.";
            return View(model);
        }

        if (command == "SendOtp")
        {
            model.IsPhoneValidated = true;
            var otpResult = await _otpService.SendOtpAsync(phoneNumber, cancellationToken);
            if (!otpResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, otpResult.Message);
                return View(model);
            }

            model.IsOtpSent = true;
            model.VerificationId = string.IsNullOrWhiteSpace(otpResult.VerificationId)
                ? HttpContext.Session.GetString("ResetPasswordVerificationId") ?? string.Empty
                : otpResult.VerificationId;

            if (!string.IsNullOrWhiteSpace(model.VerificationId))
            {
                HttpContext.Session.SetString("ResetPasswordVerificationId", model.VerificationId);
            }

            TempData["Success"] = otpResult.Message;
            return View(model);
        }

        if (command == "ValidateOtp")
        {
            model.IsPhoneValidated = true;
            model.IsOtpSent = true;
            model.VerificationId = string.IsNullOrWhiteSpace(model.VerificationId)
                ? HttpContext.Session.GetString("ResetPasswordVerificationId") ?? string.Empty
                : model.VerificationId;

            if (string.IsNullOrWhiteSpace(model.VerificationId) || string.IsNullOrWhiteSpace(model.OtpCode))
            {
                ModelState.AddModelError(nameof(model.OtpCode), "Enter OTP.");
                return View(model);
            }

            var otpResult = await _otpService.ValidateOtpAsync(model.VerificationId, phoneNumber, model.OtpCode.Trim(), cancellationToken);
            if (!otpResult.Succeeded)
            {
                ModelState.AddModelError(nameof(model.OtpCode), otpResult.Message);
                return View(model);
            }

            model.IsOtpValidated = true;
            HttpContext.Session.Remove("ResetPasswordVerificationId");
            TempData["Success"] = "OTP verified. Enter a new password.";
            return View(model);
        }

        model.IsPhoneValidated = true;
        model.IsOtpSent = true;
        model.IsOtpValidated = true;
        if (command != "ResetPassword")
        {
            ModelState.AddModelError(string.Empty, "Invalid reset request.");
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(model.NewPassword))
        {
            ModelState.AddModelError(nameof(model.NewPassword), "New password is required.");
        }

        if (string.IsNullOrWhiteSpace(model.ConfirmPassword))
        {
            ModelState.AddModelError(nameof(model.ConfirmPassword), "Confirm password is required.");
        }

        if (!string.Equals(model.NewPassword, model.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.ConfirmPassword), "Passwords do not match.");
        }

        if (!ModelState.IsValid) return View(model);

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        TempData["Success"] = "Password reset completed.";
        return RedirectToAction(nameof(Login));
    }

    private void ClearResetPasswordModelState(string command)
    {
        if (command != "ResetPassword")
        {
            ModelState.Remove(nameof(ResetPasswordViewModel.NewPassword));
            ModelState.Remove(nameof(ResetPasswordViewModel.ConfirmPassword));
        }

        if (command != "ValidateOtp")
        {
            ModelState.Remove(nameof(ResetPasswordViewModel.OtpCode));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            IsAdmin = await _userManager.IsInRoleAsync(user, "Admin")
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        model.IsAdmin = isAdmin;
        var passwordChangeRequested = !string.IsNullOrWhiteSpace(model.NewPassword) || !string.IsNullOrWhiteSpace(model.ConfirmPassword);
        if (passwordChangeRequested && !isAdmin)
        {
            ModelState.AddModelError(nameof(model.NewPassword), "Only admins can change password from profile.");
        }

        if (passwordChangeRequested && string.IsNullOrWhiteSpace(model.NewPassword))
        {
            ModelState.AddModelError(nameof(model.NewPassword), "New password is required.");
        }

        if (passwordChangeRequested && string.IsNullOrWhiteSpace(model.ConfirmPassword))
        {
            ModelState.AddModelError(nameof(model.ConfirmPassword), "Confirm password is required.");
        }

        if (!ModelState.IsValid) return View(model);

        var phone = model.PhoneNumber.Trim();
        var duplicatePhone = await _userManager.Users.AnyAsync(x => x.Id != user.Id && x.PhoneNumber == phone);
        if (duplicatePhone)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "This phone number is already used by another account.");
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = phone;
        user.UserName = phone;
        user.Email = model.Email?.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (passwordChangeRequested)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResult = await _userManager.ResetPasswordAsync(user, token, model.NewPassword!);
            if (!passwordResult.Succeeded)
            {
                foreach (var error in passwordResult.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            await _signInManager.SignOutAsync();
            TempData["Success"] = "Password changed successfully. Please log in again.";
            return RedirectToAction(nameof(Login));
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var orders = await _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .Where(x => x.ApplicationUserId == user.Id)
            .OrderByDescending(x => x.CreatedOnUtc)
            .Select(x => new CustomerOrderViewModel
            {
                Id = x.Id,
                OrderNumber = x.OrderNumber,
                TotalAmount = x.TotalAmount,
                OrderStatus = x.Status.ToString(),
                PaymentStatus = x.PaymentStatus.ToString(),
                PaymentType = x.PaymentType!.Name,
                TrackingNumber = x.TrackingNumber,
                CreatedOnUtc = x.CreatedOnUtc
            })
            .ToListAsync(cancellationToken);

        return View(orders);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> OrderDetails(string orderNumber, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (string.IsNullOrWhiteSpace(orderNumber)) return RedirectToAction(nameof(Orders));

        var order = await _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .Where(x => x.ApplicationUserId == user.Id && x.OrderNumber == orderNumber)
            .Select(x => new CustomerOrderDetailsViewModel
            {
                Id = x.Id,
                OrderNumber = x.OrderNumber,
                CustomerName = x.CustomerName,
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                AddressLine1 = x.AddressLine1,
                AddressLine2 = x.AddressLine2,
                City = x.City,
                State = x.State,
                PostalCode = x.PostalCode,
                Notes = x.Notes,
                TotalAmount = x.TotalAmount,
                OrderStatus = x.Status.ToString(),
                PaymentStatus = x.PaymentStatus.ToString(),
                PaymentType = x.PaymentType!.Name,
                TrackingNumber = x.TrackingNumber,
                RefundMode = x.RefundMode,
                RefundUtrNumber = x.RefundUtrNumber,
                CreatedOnUtc = x.CreatedOnUtc,
                Items = x.Items.Select(item => new CustomerOrderItemViewModel
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product!.Name,
                    ProductSize = item.ProductSize,
                    IsReturnable = item.IsReturnable,
                    ImageUrl = item.Product.ImageUrl,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (order == null) return NotFound();

        await ApplyReviewStateAsync(order, user.Id, cancellationToken);
        return View(order);
    }

    private async Task ApplyReviewStateAsync(CustomerOrderDetailsViewModel order, string userId, CancellationToken cancellationToken)
    {
        var itemIds = order.Items.Select(x => x.Id).ToList();
        var reviews = await _context.ProductReviews.AsNoTracking()
            .Where(x => itemIds.Contains(x.OrderItemId) && x.ApplicationUserId == userId)
            .Select(x => new
            {
                x.OrderItemId,
                Status = x.Status.ToString(),
                x.Rating,
                x.ReviewText
            })
            .ToListAsync(cancellationToken);

        foreach (var item in order.Items)
        {
            var review = reviews.FirstOrDefault(x => x.OrderItemId == item.Id);
            item.CanReview = order.OrderStatus == OrderStatus.Delivered.ToString() && review == null;
            item.ReviewStatus = review?.Status ?? string.Empty;
            item.ReviewRating = review?.Rating;
            item.ReviewText = review?.ReviewText ?? string.Empty;
        }
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> Addresses(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var addresses = await _context.CustomerAddresses.AsNoTracking()
            .Where(x => x.ApplicationUserId == user.Id)
            .OrderByDescending(x => x.IsDefault)
            .ThenByDescending(x => x.CreatedOnUtc)
            .Select(x => new CustomerAddressViewModel
            {
                Id = x.Id,
                Label = x.Label,
                AddressLine1 = x.AddressLine1,
                AddressLine2 = x.AddressLine2,
                City = x.City,
                State = x.State,
                PostalCode = x.PostalCode,
                IsDefault = x.IsDefault
            })
            .ToListAsync(cancellationToken);

        return View(addresses);
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> EditAddress(int? id, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (id == null) return View(new CustomerAddressViewModel());

        var address = await _context.CustomerAddresses.AsNoTracking()
            .Where(x => x.Id == id.Value && x.ApplicationUserId == user.Id)
            .Select(x => new CustomerAddressViewModel
            {
                Id = x.Id,
                Label = x.Label,
                AddressLine1 = x.AddressLine1,
                AddressLine2 = x.AddressLine2,
                City = x.City,
                State = x.State,
                PostalCode = x.PostalCode,
                IsDefault = x.IsDefault
            })
            .FirstOrDefaultAsync(cancellationToken);

        return address == null ? NotFound() : View(address);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(CustomerAddressViewModel model, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var currentCount = await _context.CustomerAddresses.CountAsync(x => x.ApplicationUserId == user.Id, cancellationToken);
        if (model.Id == 0 && currentCount >= 3)
        {
            ModelState.AddModelError(string.Empty, "You can save up to 3 addresses.");
        }

        if (!ModelState.IsValid) return View(model);

        var address = model.Id > 0
            ? await _context.CustomerAddresses.FirstOrDefaultAsync(x => x.Id == model.Id && x.ApplicationUserId == user.Id, cancellationToken)
            : new CustomerAddress { ApplicationUserId = user.Id, CreatedOnUtc = DateTime.UtcNow };

        if (address == null) return NotFound();

        address.Label = model.Label.Trim();
        address.AddressLine1 = model.AddressLine1.Trim();
        address.AddressLine2 = model.AddressLine2?.Trim() ?? string.Empty;
        address.City = model.City.Trim();
        address.State = model.State.Trim();
        address.PostalCode = model.PostalCode.Trim();
        address.IsDefault = model.IsDefault || currentCount == 0;
        address.ModifiedOnUtc = DateTime.UtcNow;

        if (address.IsDefault)
        {
            await _context.CustomerAddresses
                .Where(x => x.ApplicationUserId == user.Id && x.Id != address.Id)
                .ExecuteUpdateAsync(x => x.SetProperty(a => a.IsDefault, false), cancellationToken);
        }

        if (model.Id == 0) await _context.CustomerAddresses.AddAsync(address, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        TempData["Success"] = "Address saved.";
        return RedirectToAction(nameof(Addresses));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var address = await _context.CustomerAddresses.FirstOrDefaultAsync(x => x.Id == id && x.ApplicationUserId == user.Id, cancellationToken);
        if (address != null)
        {
            _context.CustomerAddresses.Remove(address);
            await _context.SaveChangesAsync(cancellationToken);
            TempData["Success"] = "Address deleted.";
        }

        return RedirectToAction(nameof(Addresses));
    }
}
