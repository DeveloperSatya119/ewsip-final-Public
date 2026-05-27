using System.Text;
using ewsip.infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ewsip.web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index() => View();

    public async Task<IActionResult> Products(CancellationToken cancellationToken)
    {
        var products = await _context.Products.AsNoTracking()
            .Include(x => x.Category)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Name,Category,Price,Old Price,Stock,Active,Returnable,Amazon Url");
        foreach (var product in products)
        {
            csv.AppendLine(string.Join(",", Csv(product.Name), Csv(product.Category?.Name), product.Price, product.OldPrice, product.StockQuantity, product.IsActive, product.IsReturnable, Csv(product.AmazonUrl)));
        }

        return CsvFile(csv.ToString(), "product-report.csv");
    }

    public async Task<IActionResult> Sales(CancellationToken cancellationToken)
    {
        var orders = await _context.Orders.AsNoTracking()
            .Include(x => x.Items).ThenInclude(x => x.Product)
            .OrderByDescending(x => x.CreatedOnUtc)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Order Number,Date,Customer,Phone,Product,Size,Qty,Unit Price,Line Total,Order Status,Payment Status");
        foreach (var order in orders)
        {
            foreach (var item in order.Items)
            {
                csv.AppendLine(string.Join(",",
                    Csv(order.OrderNumber),
                    order.CreatedOnUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    Csv(order.CustomerName),
                    Csv(order.PhoneNumber),
                    Csv(item.Product?.Name),
                    Csv(item.ProductSize),
                    item.Quantity,
                    item.UnitPrice,
                    item.TotalPrice,
                    order.Status,
                    order.PaymentStatus));
            }
        }

        return CsvFile(csv.ToString(), "sales-report.csv");
    }

    private static FileContentResult CsvFile(string csv, string fileName) =>
        new(Encoding.UTF8.GetBytes(csv), "text/csv") { FileDownloadName = fileName };

    private static string Csv(string? value)
    {
        value ??= string.Empty;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
