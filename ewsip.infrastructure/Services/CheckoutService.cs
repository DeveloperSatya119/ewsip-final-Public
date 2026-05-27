using ewsip.application.Common;
using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.domain.Entities;
using ewsip.infrastructure.Identity;
using ewsip.infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ewsip.infrastructure.Services;

public class CheckoutService : ICheckoutService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOtpService _otpService;

    public CheckoutService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IOtpService otpService)
    {
        _context = context;
        _userManager = userManager;
        _otpService = otpService;
    }

    public async Task<OperationResult<string>> CheckoutAsync(CheckoutRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0) return OperationResult<string>.Failure("Add at least one product.");

        var phone = request.PhoneNumber.Trim();
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.PhoneNumber == phone, cancellationToken);
        
        if (user == null)
        {
            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return OperationResult<string>.Failure("Password is required for new customers.");
            }

            user = new ApplicationUser
            {
                UserName = phone,
                PhoneNumber = phone,
                FullName = request.CustomerName,
                Email = request.Email,
                RegisteredOnUtc = DateTime.UtcNow
            };
            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded) return OperationResult<string>.Failure(string.Join(", ", createResult.Errors.Select(x => x.Description)));
            await _userManager.AddToRoleAsync(user, "Customer");
            await _context.CustomerAddresses.AddAsync(new CustomerAddress
            {
                ApplicationUserId = user.Id,
                Label = "Home",
                AddressLine1 = request.AddressLine1,
                AddressLine2 = request.AddressLine2,
                City = request.City,
                State = request.State,
                PostalCode = request.PostalCode,
                IsDefault = true,
                CreatedOnUtc = DateTime.UtcNow
            }, cancellationToken);
            await _otpService.SendOtpAsync(phone, cancellationToken);
        }

        var itemIds = request.Items.Select(x => x.ProductId).ToList();
        var products = await _context.Products.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToListAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}",
            CustomerName = request.CustomerName,
            PhoneNumber = phone,
            Email = request.Email,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            PostalCode = request.PostalCode,
            Notes = request.Notes ?? string.Empty,
            PaymentTypeId = request.PaymentTypeId,
            ApplicationUserId = user.Id,
            CreatedOnUtc = DateTime.UtcNow
        };

        foreach (var item in request.Items)
        {
            var product = products.FirstOrDefault(x => x.Id == item.ProductId);
            if (product == null) continue;
            if (product.StockQuantity <= 0)
            {
                return OperationResult<string>.Failure($"{product.Name} is unavailable.");
            }
            if (item.Quantity > product.StockQuantity)
            {
                return OperationResult<string>.Failure($"{product.Name} has only {product.StockQuantity} item(s) available.");
            }
            var quantity = Math.Clamp(item.Quantity, 1, product.StockQuantity);
            var total = product.Price * quantity;
            product.StockQuantity -= quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductSize = item.ProductSize,
                IsReturnable = product.IsReturnable,
                Quantity = quantity,
                UnitPrice = product.Price,
                TotalPrice = total,
                CreatedOnUtc = DateTime.UtcNow
            });
            order.TotalAmount += total;
        }

        if (order.Items.Count == 0) return OperationResult<string>.Failure("Cart products are no longer available.");

        await _context.Orders.AddAsync(order, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult<string>.Success(order.OrderNumber, "Order placed successfully.");
    }
}
