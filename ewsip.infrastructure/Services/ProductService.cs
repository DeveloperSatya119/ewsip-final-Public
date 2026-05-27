using ewsip.application.Common;
using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.domain.Entities;
using ewsip.domain.Enums;
using ewsip.infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ewsip.infrastructure.Services;

public class ProductService : IProductService
{
    private readonly ApplicationDbContext _context;
    public ProductService(ApplicationDbContext context) { _context = context; }

    public async Task<IReadOnlyList<ProductDto>> GetActiveProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _context.Products.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Images)
            .Include(x => x.Reviews.Where(review => review.Status == ReviewStatus.Approved))
            .Where(x => x.IsActive).OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return products.Select(ToDto).ToList();
    }

    public async Task<ProductDto?> GetActiveProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Images)
            .Include(x => x.Reviews.Where(review => review.Status == ReviewStatus.Approved))
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);

        return product == null ? null : ToDto(product);
    }

    public async Task<PagedResultDto<ProductDto>> GetAdminProductsAsync(ProductAdminQueryDto query, CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(query.PageNumber, 1);
        var pageSize = query.PageSize is >= 5 and <= 100 ? query.PageSize : 10;
        var products = _context.Products.AsNoTracking().Include(x => x.Category).Include(x => x.Images).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            products = products.Where(x =>
                x.Name.Contains(searchTerm) ||
                x.ShortDescription.Contains(searchTerm) ||
                x.Description.Contains(searchTerm));
        }

        if (query.CategoryId.HasValue)
        {
            products = products.Where(x => x.CategoryId == query.CategoryId.Value);
        }

        if (query.IsActive.HasValue)
        {
            products = products.Where(x => x.IsActive == query.IsActive.Value);
        }

        var totalCount = await products.CountAsync(cancellationToken);
        var items = await products
            .OrderByDescending(x => x.CreatedOnUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ProductDto>
        {
            Items = items.Select(ToDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await _context.Categories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CategoryDto { Id = x.Id, Name = x.Name }).ToListAsync(cancellationToken);

    public async Task<ProductEditDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.AsNoTracking().Include(x => x.Images)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return product == null
            ? null
            : new ProductEditDto
            {
                Id = product.Id,
                Name = product.Name,
                ShortDescription = product.ShortDescription,
                Description = product.Description,
                HsnCode = product.HsnCode,
                SizeOptions = SplitSizeOptions(product.SizeOptions).ToList(),
                Price = product.Price,
                OldPrice = product.OldPrice,
                StockQuantity = product.StockQuantity,
                ImageUrl = product.ImageUrl,
                ImageUrls = product.Images.OrderBy(image => image.SortOrder).Select(image => image.ImageUrl).ToList(),
                AmazonUrl = product.AmazonUrl,
                CategoryId = product.CategoryId,
                IsReturnable = product.IsReturnable,
                IsActive = product.IsActive
            };
    }

    public async Task<OperationResult> SaveAsync(ProductEditDto request, CancellationToken cancellationToken = default)
    {
        var entity = request.Id > 0
            ? await _context.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            : new Product { CreatedOnUtc = DateTime.UtcNow };
        if (entity == null) return OperationResult.Failure("Product not found.");

        entity.Name = request.Name;
        entity.Slug = request.Name.Trim().ToLowerInvariant().Replace(" ", "-");
        entity.ShortDescription = request.ShortDescription;
        entity.Description = request.Description;
        entity.HsnCode = request.HsnCode?.Trim() ?? string.Empty;
        entity.SizeOptions = JoinSizeOptions(request.SizeOptions);
        entity.Price = request.Price;
        entity.OldPrice = request.OldPrice;
        entity.StockQuantity = request.StockQuantity;
        entity.ImageUrl = request.ImageUrl;
        entity.AmazonUrl = request.AmazonUrl?.Trim() ?? string.Empty;
        entity.CategoryId = request.CategoryId;
        entity.IsReturnable = request.IsReturnable;
        entity.IsActive = request.IsActive;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        var galleryUrls = request.ImageUrls
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x => !string.Equals(x, entity.ImageUrl, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var removedImages = entity.Images.Where(x => !galleryUrls.Contains(x.ImageUrl, StringComparer.OrdinalIgnoreCase)).ToList();
        foreach (var removedImage in removedImages)
        {
            entity.Images.Remove(removedImage);
        }

        for (var index = 0; index < galleryUrls.Count; index++)
        {
            var imageUrl = galleryUrls[index];
            var image = entity.Images.FirstOrDefault(x => string.Equals(x.ImageUrl, imageUrl, StringComparison.OrdinalIgnoreCase));
            if (image == null)
            {
                entity.Images.Add(new ProductImage
                {
                    ImageUrl = imageUrl,
                    SortOrder = index,
                    CreatedOnUtc = DateTime.UtcNow,
                    ModifiedOnUtc = DateTime.UtcNow
                });
            }
            else
            {
                image.SortOrder = index;
                image.ModifiedOnUtc = DateTime.UtcNow;
            }
        }

        if (request.Id == 0) await _context.Products.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success("Product saved.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Products.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null) return OperationResult.Failure("Product not found.");
        _context.Products.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success("Product deleted.");
    }

    private static ProductDto ToDto(Product product)
    {
        var imageUrls = new[] { product.ImageUrl }
            .Concat(product.Images.OrderBy(image => image.SortOrder).Select(image => image.ImageUrl))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            CategoryName = product.Category?.Name ?? string.Empty,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            HsnCode = product.HsnCode,
            SizeOptions = SplitSizeOptions(product.SizeOptions),
            Price = product.Price,
            OldPrice = product.OldPrice,
            StockQuantity = product.StockQuantity,
            ImageUrl = product.ImageUrl,
            ImageUrls = imageUrls,
            AmazonUrl = product.AmazonUrl,
            IsReturnable = product.IsReturnable,
            IsActive = product.IsActive,
            Reviews = product.Reviews
                .Where(x => x.Status == ReviewStatus.Approved)
                .OrderByDescending(x => x.CreatedOnUtc)
                .Select(x => new ProductReviewDto
                {
                    Id = x.Id,
                    CustomerName = x.CustomerName,
                    Rating = x.Rating,
                    ReviewText = x.ReviewText,
                    CreatedOnUtc = x.CreatedOnUtc
                })
                .ToList()
        };
    }

    private static IReadOnlyList<string> SplitSizeOptions(string sizeOptions) =>
        SortSizeOptions(sizeOptions
            .Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList());

    private static string JoinSizeOptions(IEnumerable<string> sizeOptions) =>
        string.Join(", ", SortSizeOptions(sizeOptions
            .SelectMany(x => x.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()));

    private static IReadOnlyList<string> SortSizeOptions(IReadOnlyList<string> sizeOptions) =>
        sizeOptions.OrderBy(GetComparableSize).ThenBy(x => x).ToList();

    private static decimal GetComparableSize(string sizeOption)
    {
        var match = System.Text.RegularExpressions.Regex.Match(sizeOption.Trim(), @"^([0-9]+(?:\.[0-9]+)?)\s*(.*)$");
        if (!match.Success || !decimal.TryParse(match.Groups[1].Value, out var value)) return decimal.MaxValue;

        return match.Groups[2].Value.Trim().ToLowerInvariant() switch
        {
            "mg" or "milligram" or "milligrams" => value / 1000m,
            "g" or "gm" or "gram" or "grams" => value,
            "kg" or "kilogram" or "kilograms" => value * 1000m,
            "ml" or "millilitre" or "milliliter" => value,
            "l" or "ltr" or "litre" or "liter" => value * 1000m,
            "piece" or "pieces" or "pc" or "pcs" => value,
            _ => value
        };
    }
}
