using System.ComponentModel.DataAnnotations;

namespace ewsip.application.DTOs;

public class ProductEditDto
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(200)] public string ShortDescription { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    [StringLength(30)] public string HsnCode { get; set; } = string.Empty;
    public List<string> SizeOptions { get; set; } = [];
    [Range(0.01, 999999)] public decimal Price { get; set; }
    [Range(0, 999999)] public decimal? OldPrice { get; set; }
    [Range(0, int.MaxValue)] public int StockQuantity { get; set; }
    [Required] public string ImageUrl { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = [];
    [Url] public string? AmazonUrl { get; set; }
    [Required] public int CategoryId { get; set; }
    public bool IsReturnable { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
