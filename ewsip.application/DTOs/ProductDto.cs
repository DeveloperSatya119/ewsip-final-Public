namespace ewsip.application.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string HsnCode { get; set; } = string.Empty;
    public IReadOnlyList<string> SizeOptions { get; set; } = [];
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public IReadOnlyList<string> ImageUrls { get; set; } = [];
    public string AmazonUrl { get; set; } = string.Empty;
    public bool IsReturnable { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<ProductReviewDto> Reviews { get; set; } = [];
    public double AverageRating => Reviews.Count == 0 ? 0 : Math.Round(Reviews.Average(x => x.Rating), 1);
}

public class ProductReviewDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string ReviewText { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
}
