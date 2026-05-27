using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.domain.Entities;
using ewsip.domain.Enums;
using ewsip.infrastructure.Identity;
using ewsip.infrastructure.Persistence;
using ewsip.web.Models;
using ewsip.web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ewsip.web.Controllers;

public class StoreController : Controller
{
    private const string CartSessionKey = "StoreCart";
    private readonly IProductService _productService;
    private readonly IPaymentTypeService _paymentTypeService;
    private readonly ICheckoutService _checkoutService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly SimpleInvoicePdfService _invoicePdfService;

    public StoreController(
        IProductService productService,
        IPaymentTypeService paymentTypeService,
        ICheckoutService checkoutService,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        SimpleInvoicePdfService invoicePdfService)
    {
        _productService = productService;
        _paymentTypeService = paymentTypeService;
        _checkoutService = checkoutService;
        _userManager = userManager;
        _context = context;
        _invoicePdfService = invoicePdfService;
    }

    public IActionResult Home()
    {
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var viewModel = new StoreIndexViewModel
        {
            Products = await _productService.GetActiveProductsAsync(cancellationToken),
            PaymentTypes = await _paymentTypeService.GetAllAsync(cancellationToken),
            CartCount = GetCart().Sum(x => x.Quantity)
        };
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetActiveProductByIdAsync(id, cancellationToken);
        return product == null ? NotFound() : View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1, string? productSize = null, CancellationToken cancellationToken = default)
    {
        await AddProductToCart(productId, quantity, productSize, cancellationToken);
        TempData["Success"] = "Product added to cart.";
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(int productId, int quantity = 1, string? productSize = null, CancellationToken cancellationToken = default)
    {
        await AddProductToCart(productId, quantity, productSize, cancellationToken);
        return RedirectToAction(nameof(Checkout));
    }

    [HttpGet]
    public async Task<IActionResult> Cart(CancellationToken cancellationToken)
    {
        var cart = await RefreshCartAsync(cancellationToken);
        return View(new CartViewModel { Items = cart });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateCart(List<CartLineViewModel> items)
    {
        var cart = GetCart();
        foreach (var item in items)
        {
            var cartItem = cart.FirstOrDefault(x => x.ProductId == item.ProductId && x.ProductSize == item.ProductSize);
            if (cartItem == null) continue;
            cartItem.Quantity = Math.Clamp(item.Quantity, 1, Math.Min(cartItem.StockQuantity, 99));
        }
        
        SaveCart(cart.Where(x => x.Quantity > 0).ToList());
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(int productId, string? productSize = null)
    {
        var cart = GetCart();
        cart.RemoveAll(x => x.ProductId == productId && x.ProductSize == (productSize ?? string.Empty));
        SaveCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var cart = await RefreshCartAsync(cancellationToken);
        if (cart.Count == 0)
        {
            TempData["Error"] = "Add at least one product before checkout.";
            return RedirectToAction(nameof(Cart));
        }
        if (cart.Any(x => !x.IsAvailable))
        {
            TempData["Error"] = "One or more cart products are unavailable or exceed current stock.";
            return RedirectToAction(nameof(Cart));
        }

        var model = new CheckoutFormViewModel { CartItems = cart };
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                model.CustomerName = user.FullName;
                model.PhoneNumber = user.PhoneNumber ?? user.UserName ?? string.Empty;
                model.Email = user.Email ?? string.Empty;
            }
        }

        return await CheckoutView(model, cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutFormViewModel model, CancellationToken cancellationToken)
    {
        var cart = GetCart();
        model.CartItems = cart;
        if (cart.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Add at least one product before checkout.");
        }
        if (cart.Any(x => !x.IsAvailable))
        {
            ModelState.AddModelError(string.Empty, "One or more cart products are unavailable or exceed current stock.");
        }

        var existingUser = User.Identity?.IsAuthenticated == true
            ? await _userManager.GetUserAsync(User)
            : string.IsNullOrWhiteSpace(model.PhoneNumber)
                ? null
                : await _userManager.Users.FirstOrDefaultAsync(x => x.PhoneNumber == model.PhoneNumber.Trim(), cancellationToken);
        if (existingUser == null && string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required for new customers.");
        }

        if (!ModelState.IsValid) return await CheckoutView(model, cancellationToken);

        var request = new CheckoutRequestDto
        {
            CustomerName = model.CustomerName, PhoneNumber = model.PhoneNumber, Email = model.Email,
            AddressLine1 = model.AddressLine1, AddressLine2 = model.AddressLine2, City = model.City, State = model.State,
            PostalCode = model.PostalCode, Notes = model.Notes ?? string.Empty, Password = model.Password, PaymentTypeId = model.PaymentTypeId,
            Items = cart.Select(x => new CheckoutItemDto { ProductId = x.ProductId, ProductName = x.ProductName, ProductSize = x.ProductSize, Quantity = x.Quantity, UnitPrice = x.UnitPrice }).ToList()
        };

        var result = await _checkoutService.CheckoutAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return await CheckoutView(model, cancellationToken);
        }

        SaveCart(new List<CartLineViewModel>());
        TempData["Success"] = $"Order placed. Order number: {result.Data}";
        return RedirectToAction(nameof(OrderDetails), new { orderNumber = result.Data });
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(string orderNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return RedirectToAction(nameof(Index));

        var order = await _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .Where(x => x.OrderNumber == orderNumber)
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

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                await ApplyReviewStateAsync(order, user.Id, cancellationToken);
            }
        }

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(string orderNumber, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.AsNoTracking()
            .Include(x => x.PaymentType)
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.OrderNumber == orderNumber, cancellationToken);
        if (order == null) return NotFound();

        var pdf = _invoicePdfService.CreateInvoice(order);
        return File(pdf, "application/pdf", $"invoice-{order.OrderNumber}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendProductMessage(string orderNumber, int orderItemId, string requestType, string message, CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.OrderNumber == orderNumber, cancellationToken);
        if (order == null) return NotFound();

        var item = order.Items.FirstOrDefault(x => x.Id == orderItemId);
        if (item == null) return NotFound();

        requestType = string.IsNullOrWhiteSpace(requestType) ? "Message" : requestType.Trim();
        var isActionRequest = string.Equals(requestType, "Cancel", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(requestType, "Return", StringComparison.OrdinalIgnoreCase);
        if (isActionRequest && !item.IsReturnable)
        {
            TempData["Error"] = "This product is non-returnable. Send a message to admin instead.";
            return RedirectToAction(nameof(OrderDetails), new { orderNumber });
        }

        if (string.Equals(requestType, "Cancel", StringComparison.OrdinalIgnoreCase))
        {
            order.Status = ewsip.domain.Enums.OrderStatus.Cancelled;
            order.PaymentStatus = ewsip.domain.Enums.PaymentStatus.RefundPending;
            order.ModifiedOnUtc = DateTime.UtcNow;
        }

        await _context.CustomerProductMessages.AddAsync(new ewsip.domain.Entities.CustomerProductMessage
        {
            OrderId = order.Id,
            OrderItemId = item.Id,
            ProductId = item.ProductId,
            ApplicationUserId = order.ApplicationUserId,
            CustomerName = order.CustomerName,
            PhoneNumber = order.PhoneNumber,
            RequestType = requestType,
            Message = string.IsNullOrWhiteSpace(message) ? $"{requestType} request for {item.Product?.Name}" : message.Trim(),
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = string.Equals(requestType, "Cancel", StringComparison.OrdinalIgnoreCase)
            ? "Order cancelled. Refund status is marked as refunded."
            : "Message sent to admin.";
        return RedirectToAction(nameof(OrderDetails), new { orderNumber });
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(string orderNumber, int orderItemId, int rating, string reviewText, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        rating = Math.Clamp(rating, 1, 5);
        reviewText = reviewText?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(reviewText))
        {
            TempData["Error"] = "Review text is required.";
            return RedirectToAction("OrderDetails", "Account", new { orderNumber });
        }

        var order = await _context.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x =>
                x.OrderNumber == orderNumber &&
                x.ApplicationUserId == user.Id &&
                x.Status == OrderStatus.Delivered,
                cancellationToken);

        if (order == null)
        {
            TempData["Error"] = "Reviews can be added after delivery is complete.";
            return RedirectToAction("OrderDetails", "Account", new { orderNumber });
        }

        var item = order.Items.FirstOrDefault(x => x.Id == orderItemId);
        if (item == null) return NotFound();

        var alreadyReviewed = await _context.ProductReviews.AnyAsync(x =>
            x.OrderItemId == orderItemId &&
            x.ApplicationUserId == user.Id,
            cancellationToken);

        if (alreadyReviewed)
        {
            TempData["Error"] = "Review already submitted for this product.";
            return RedirectToAction("OrderDetails", "Account", new { orderNumber });
        }

        await _context.ProductReviews.AddAsync(new ProductReview
        {
            ProductId = item.ProductId,
            OrderId = order.Id,
            OrderItemId = item.Id,
            ApplicationUserId = user.Id,
            CustomerName = user.FullName,
            Rating = rating,
            ReviewText = reviewText,
            Status = ReviewStatus.Pending,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Review submitted for admin approval.";
        return RedirectToAction("OrderDetails", "Account", new { orderNumber });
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

    private async Task AddProductToCart(int productId, int quantity, string? productSize, CancellationToken cancellationToken)
    {
        var product = (await _productService.GetActiveProductsAsync(cancellationToken)).FirstOrDefault(x => x.Id == productId);
        if (product == null) return;

        var selectedSize = product.SizeOptions.Contains(productSize ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            ? productSize!.Trim()
            : product.SizeOptions.FirstOrDefault() ?? string.Empty;
        var cart = GetCart();
        var line = cart.FirstOrDefault(x => x.ProductId == product.Id && x.ProductSize == selectedSize);
        if (line == null)
        {
            cart.Add(new CartLineViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ProductSize = selectedSize,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                StockQuantity = product.StockQuantity,
                Quantity = Math.Clamp(quantity, 1, Math.Min(product.StockQuantity, 99))
            });
        }
        else
        {
            line.Quantity = Math.Clamp(line.Quantity + quantity, 1, Math.Min(line.StockQuantity, 99));
        }

        SaveCart(cart);
    }

    private async Task<ViewResult> CheckoutView(CheckoutFormViewModel model, CancellationToken cancellationToken)
    {
        ViewBag.PaymentTypes = await _paymentTypeService.GetAllAsync(cancellationToken);
        ViewBag.CustomerAddresses = Array.Empty<CustomerAddressViewModel>();

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                ViewBag.CustomerAddresses = await _context.CustomerAddresses.AsNoTracking()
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
            }
        }

        return View("Checkout", model);
    }

    private List<CartLineViewModel> GetCart()
    {
        var json = HttpContext.Session.GetString(CartSessionKey);
        return string.IsNullOrWhiteSpace(json)
            ? new List<CartLineViewModel>()
            : JsonSerializer.Deserialize<List<CartLineViewModel>>(json) ?? new List<CartLineViewModel>();
    }

    private void SaveCart(List<CartLineViewModel> cart)
    {
        HttpContext.Session.SetString(CartSessionKey, JsonSerializer.Serialize(cart));
    }

    private async Task<List<CartLineViewModel>> RefreshCartAsync(CancellationToken cancellationToken)
    {
        var cart = GetCart();
        if (cart.Count == 0) return cart;

        var productIds = cart.Select(x => x.ProductId).Distinct().ToList();
        var products = await _context.Products.AsNoTracking()
            .Where(x => productIds.Contains(x.Id) && x.IsActive)
            .Select(x => new { x.Id, x.StockQuantity, x.Price, x.ImageUrl, x.Name })
            .ToListAsync(cancellationToken);

        foreach (var line in cart)
        {
            var product = products.FirstOrDefault(x => x.Id == line.ProductId);
            if (product == null)
            {
                line.StockQuantity = 0;
                continue;
            }

            line.ProductName = product.Name;
            line.ImageUrl = product.ImageUrl;
            line.UnitPrice = product.Price;
            line.StockQuantity = product.StockQuantity;
        }

        SaveCart(cart);
        return cart;
    }
}
