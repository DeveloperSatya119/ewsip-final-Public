using ewsip.application.Common;
using ewsip.application.DTOs;

namespace ewsip.application.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetActiveProductsAsync(CancellationToken cancellationToken = default);
    Task<ProductDto?> GetActiveProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResultDto<ProductDto>> GetAdminProductsAsync(ProductAdminQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<ProductEditDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveAsync(ProductEditDto request, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
