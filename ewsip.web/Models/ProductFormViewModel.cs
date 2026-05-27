using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ewsip.web.Models;

public class ProductFormViewModel
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(200)] public string ShortDescription { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    [StringLength(30)] public string HsnCode { get; set; } = string.Empty;
    public List<ProductSizeFormViewModel> SizeOptions { get; set; } = [];
    [Range(0.01, 999999)] public decimal Price { get; set; }
    [Range(0, 999999)] public decimal? OldPrice { get; set; }
    [Range(0, int.MaxValue)] public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public IFormFile? ImageFile { get; set; }
    [ValidateNever]
    public List<IFormFile>? AdditionalImageFiles { get; set; }
    [ValidateNever]
    public List<string> ExistingImageUrls { get; set; } = [];
    [Url] public string? AmazonUrl { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required] public bool? IsReturnable { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public class ProductSizeFormViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Unit { get; set; } = "gram";
}
