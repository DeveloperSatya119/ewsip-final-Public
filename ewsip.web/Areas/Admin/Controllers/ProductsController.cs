using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private readonly IProductService _productService;
    private readonly IWebHostEnvironment _environment;
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public ProductsController(IProductService productService, IWebHostEnvironment environment)
    {
        _productService = productService;
        _environment = environment;
    }

    public async Task<IActionResult> Index([FromQuery] ProductAdminQueryDto query, CancellationToken cancellationToken)
    {
        ViewBag.Categories = await GetCategorySelectListAsync(query.CategoryId, cancellationToken);
        ViewBag.Query = query;
        return View(await _productService.GetAdminProductsAsync(query, cancellationToken));
    }
    public async Task<IActionResult> Create(CancellationToken cancellationToken) { await LoadCategoriesAsync(cancellationToken); return View("Edit", new ProductFormViewModel()); }
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var model = await _productService.GetByIdAsync(id, cancellationToken);
        if (model == null) return NotFound();
        await LoadCategoriesAsync(cancellationToken);
        return View(ToFormModel(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Remove(nameof(ProductFormViewModel.AdditionalImageFiles));
        model.ExistingImageUrls ??= [];

        if (!ModelState.IsValid) { await LoadCategoriesAsync(cancellationToken); return View(model); }

        if (model.ImageFile != null)
        {
            var uploadResult = await SaveProductImageAsync(model.ImageFile, cancellationToken);
            if (!uploadResult.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), uploadResult.Message);
                await LoadCategoriesAsync(cancellationToken);
                return View(model);
            }

            model.ImageUrl = uploadResult.Path;
        }

        foreach (var imageFile in model.AdditionalImageFiles?.Where(x => x.Length > 0) ?? [])
        {
            var uploadResult = await SaveProductImageAsync(imageFile, cancellationToken);
            if (!uploadResult.Succeeded)
            {
                ModelState.AddModelError(nameof(model.AdditionalImageFiles), uploadResult.Message);
                await LoadCategoriesAsync(cancellationToken);
                return View(model);
            }

            model.ExistingImageUrls.Add(uploadResult.Path);
        }

        if (string.IsNullOrWhiteSpace(model.ImageUrl))
        {
            ModelState.AddModelError(nameof(model.ImageFile), "Choose a product image.");
            await LoadCategoriesAsync(cancellationToken);
            return View(model);
        }

        var result = await _productService.SaveAsync(ToDto(model), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Message); await LoadCategoriesAsync(cancellationToken); return View(model); }
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        TempData["Success"] = (await _productService.DeleteAsync(id, cancellationToken)).Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategoriesAsync(CancellationToken cancellationToken) =>
        ViewBag.Categories = await GetCategorySelectListAsync(null, cancellationToken);

    private async Task<List<SelectListItem>> GetCategorySelectListAsync(int? selectedCategoryId, CancellationToken cancellationToken) =>
        (await _productService.GetCategoriesAsync(cancellationToken))
        .Select(x => new SelectListItem(x.Name, x.Id.ToString(), x.Id == selectedCategoryId))
        .ToList();

    private async Task<(bool Succeeded, string Message, string Path)> SaveProductImageAsync(IFormFile image, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension))
        {
            return (false, "Only JPG, PNG, and WEBP images are allowed.", string.Empty);
        }

        if (image.Length > 2 * 1024 * 1024)
        {
            return (false, "Image size must be 2 MB or less.", string.Empty);
        }

        var uploadDirectory = Path.Combine(_environment.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var absolutePath = Path.Combine(uploadDirectory, fileName);
        await using var stream = System.IO.File.Create(absolutePath);
        await image.CopyToAsync(stream, cancellationToken);

        return (true, string.Empty, $"/uploads/products/{fileName}");
    }

    private static ProductFormViewModel ToFormModel(ProductEditDto product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        ShortDescription = product.ShortDescription,
        Description = product.Description,
        HsnCode = product.HsnCode,
        SizeOptions = product.SizeOptions.Any()
            ? product.SizeOptions.Select(ParseSizeOption).ToList()
            : [],
        Price = product.Price,
        OldPrice = product.OldPrice,
        StockQuantity = product.StockQuantity,
        ImageUrl = product.ImageUrl ?? string.Empty,
        ExistingImageUrls = product.ImageUrls.ToList(),
        AmazonUrl = product.AmazonUrl,
        CategoryId = product.CategoryId,
        IsReturnable = product.IsReturnable,
        IsActive = product.IsActive
    };

    private static ProductEditDto ToDto(ProductFormViewModel product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        ShortDescription = product.ShortDescription,
        Description = product.Description,
        HsnCode = product.HsnCode,
        SizeOptions = product.SizeOptions
            .Select(x => FormatSizeOption(x.Value, x.Unit))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList(),
        Price = product.Price,
        OldPrice = product.OldPrice,
        StockQuantity = product.StockQuantity,
        ImageUrl = product.ImageUrl ?? string.Empty,
        ImageUrls = product.ExistingImageUrls,
        AmazonUrl = product.AmazonUrl,
        CategoryId = product.CategoryId,
        IsReturnable = product.IsReturnable ?? true,
        IsActive = product.IsActive
    };

    private static ProductSizeFormViewModel ParseSizeOption(string sizeOption)
    {
        var match = System.Text.RegularExpressions.Regex.Match(sizeOption.Trim(), @"^([0-9]+(?:\.[0-9]+)?)\s*(.*)$");
        return match.Success
            ? new ProductSizeFormViewModel { Value = match.Groups[1].Value, Unit = NormalizeSizeUnit(match.Groups[2].Value) }
            : new ProductSizeFormViewModel { Value = sizeOption.Trim(), Unit = "gram" };
    }

    private static string FormatSizeOption(string value, string unit)
    {
        value = value.Trim();
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return $"{value} {NormalizeSizeUnit(unit)}";
    }

    private static string NormalizeSizeUnit(string unit) =>
        unit.Trim().ToLowerInvariant() switch
        {
            "g" or "gm" or "gram" or "grams" => "gram",
            "kg" or "kilogram" or "kilograms" => "kg",
            "mg" or "milligram" or "milligrams" => "mg",
            "ml" or "millilitre" or "milliliter" => "ml",
            "l" or "ltr" or "litre" or "liter" => "litre",
            "piece" or "pieces" or "pc" or "pcs" => "piece",
            _ => "gram"
        };
}
