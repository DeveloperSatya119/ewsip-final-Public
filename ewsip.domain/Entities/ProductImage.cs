using ewsip.domain.Common;

namespace ewsip.domain.Entities;

public class ProductImage : BaseEntity
{
    public string ImageUrl { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
}
