using System.Globalization;
using System.Text;
using ewsip.domain.Entities;
using Microsoft.AspNetCore.Hosting;

namespace ewsip.web.Services;

public class SimpleInvoicePdfService
{
    private const double PageWidth = 595;
    private const double PageHeight = 842;
    private readonly IWebHostEnvironment _environment;

    public SimpleInvoicePdfService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public byte[] CreateInvoice(Order order)
    {
        var logoPath = Path.Combine(_environment.WebRootPath, "images", "ewsip-logo.jpg");
        var logoBytes = File.Exists(logoPath) ? File.ReadAllBytes(logoPath) : null;
        return BuildPdf(order, logoBytes);
    }

    private static byte[] BuildPdf(Order order, byte[]? logoBytes)
    {
        var content = new StringBuilder();
        DrawInvoice(content, order, logoBytes != null);

        var objects = new List<byte[]>();
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        objects.Add(Ascii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"));

        var resources = logoBytes == null
            ? "<< /Font << /F1 4 0 R /F2 5 0 R >> >>"
            : "<< /Font << /F1 4 0 R /F2 5 0 R >> /XObject << /Logo 7 0 R >> >>";
        objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth:0} {PageHeight:0}] /Resources {resources} /Contents 6 0 R >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>"));

        var contentBytes = Ascii(content.ToString());
        objects.Add(Concat(Ascii($"<< /Length {contentBytes.Length} >>\nstream\n"), contentBytes, Ascii("endstream")));

        if (logoBytes != null)
        {
            objects.Add(Concat(
                Ascii($"<< /Type /XObject /Subtype /Image /Width 672 /Height 626 /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {logoBytes.Length} >>\nstream\n"),
                logoBytes,
                Ascii("\nendstream")));
        }

        return WritePdf(objects);
    }

    private static void DrawInvoice(StringBuilder content, Order order, bool hasLogo)
    {
        content.AppendLine("0.7 w");
        DrawRect(content, 30, 30, 535, 780);

        if (hasLogo)
        {
            content.AppendLine("q 118 0 0 110 55 682 cm /Logo Do Q");
        }
        else
        {
            Text(content, 55, 760, "ewsip", 34, bold: true);
        }

        Text(content, 560, 775, "Tax Invoice/Bill of Supply/Cash Memo", 16, bold: true, alignRight: true);
        Text(content, 560, 758, "(Original for Recipient)", 13, alignRight: true);

        Text(content, 55, 635, "Sold By : EWSIP", 12, bold: true);
        TextBlock(content, 55, 620, 250, new[]
        {
            "GST Registration No: 21EDZPS8894A1ZS",
            "Website: https://ewsip.com",
            "Amazon Store: https://www.amazon.in/s?k=ewsip",
            "IN"
        }, 11);

        var addressLines = BuildAddress(order);
        Text(content, 535, 635, "Billing Address :", 12, bold: true, alignRight: true);
        TextBlockRight(content, 535, 620, addressLines, 11);
        Text(content, 535, 515, "Shipping Address :", 12, bold: true, alignRight: true);
        TextBlockRight(content, 535, 500, addressLines, 11);

        var orderDate = order.CreatedOnUtc.ToLocalTime();
        Text(content, 55, 405, $"Order Number: {order.OrderNumber}", 11, bold: true);
        Text(content, 55, 389, $"Order Date: {orderDate:dd.MM.yyyy}", 11);
        Text(content, 540, 405, $"Invoice Number: INV-{order.Id:000000}", 11, bold: true, alignRight: true);
        Text(content, 540, 389, $"Invoice Date: {DateTime.Now:dd.MM.yyyy}", 11, bold: true, alignRight: true);

        DrawItemsTable(content, order);

        var bottomY = 140;
        DrawRect(content, 55, bottomY, 485, 84);
        Text(content, 60, bottomY + 62, "Amount in Words:", 12, bold: true);
        Text(content, 60, bottomY + 43, ToAmountWords(order.TotalAmount), 12, bold: true);
        Text(content, 535, bottomY + 20, "For EWSIP:", 12, bold: true, alignRight: true);
        Text(content, 535, bottomY + 6, "Authorized Signatory", 12, bold: true, alignRight: true);

        Text(content, 55, 118, "Whether tax is payable under reverse charge - No", 11);

        DrawRect(content, 55, 75, 485, 22);
        Line(content, 210, 75, 210, 97);
        Line(content, 350, 75, 350, 97);
        Line(content, 445, 75, 445, 97);
        Text(content, 60, 83, $"Txn ID: {Shorten(order.OrderNumber, 22)}", 7, bold: true);
        Text(content, 215, 83, $"Date: {orderDate:dd/MM/yyyy, HH:mm:ss}", 7, bold: true);
        Text(content, 355, 83, $"Value: {Money(order.TotalAmount)}", 7, bold: true);
        Text(content, 450, 83, $"Mode: {PaymentMode(order)}", 7, bold: true);

        Text(content, 540, 45, "Page 1 of 1", 8, alignRight: true);
    }

    private static void DrawItemsTable(StringBuilder content, Order order)
    {
        const double x = 55;
        const double y = 365;
        const double rowHeight = 56;
        var tableWidth = 485;
        var headerHeight = 24;
        var rows = Math.Max(order.Items.Count, 1);
        var totalHeight = headerHeight + (rows * rowHeight) + 22;

        DrawRect(content, x, y - totalHeight, tableWidth, totalHeight);
        DrawFilledRect(content, x, y - headerHeight, tableWidth, headerHeight, "0.82");
        Line(content, x, y - headerHeight, x + tableWidth, y - headerHeight);
        Line(content, x, y - headerHeight - (rows * rowHeight), x + tableWidth, y - headerHeight - (rows * rowHeight));

        var columns = new[] { 18d, 230d, 58d, 24d, 58d, 45d, 52d };
        var labels = new[] { "Sl.", "Description", "Unit Price", "Qty", "Net Amt", "Tax", "Total" };
        var currentX = x;
        for (var i = 0; i < columns.Length; i++)
        {
            if (i > 0) Line(content, currentX, y - totalHeight, currentX, y);
            Text(content, currentX + 3, y - 16, labels[i], 8, bold: true);
            currentX += columns[i];
        }

        var rowY = y - headerHeight;
        var serial = 1;
        foreach (var item in order.Items)
        {
            var tax = Math.Round(item.TotalPrice * 0.05m, 2);
            var net = item.TotalPrice - tax;
            Text(content, x + 7, rowY - 17, serial.ToString(CultureInfo.InvariantCulture), 8);
            var description = $"{item.Product?.Name ?? "Product"} {item.ProductSize}".Trim();
            TextBlock(content, x + 22, rowY - 15, 218, Wrap(description, 42).Take(2), 8);
            Text(content, x + 22, rowY - 45, $"HSN: {ProductHsn(item)}", 8);
            Text(content, x + 300, rowY - 24, Money(item.UnitPrice), 7, alignRight: true);
            Text(content, x + 318, rowY - 24, item.Quantity.ToString(CultureInfo.InvariantCulture), 8);
            Text(content, x + 385, rowY - 24, Money(net), 7, alignRight: true);
            Text(content, x + 430, rowY - 24, $"5% {Money(tax)}", 7, alignRight: true);
            Text(content, x + 480, rowY - 24, Money(item.TotalPrice), 7, alignRight: true);
            rowY -= rowHeight;
            serial++;
        }

        Text(content, x + 22, y - totalHeight + 7, "TOTAL:", 10, bold: true);
        Text(content, x + tableWidth - 4, y - totalHeight + 7, Money(order.TotalAmount), 10, bold: true, alignRight: true);
    }

    private static string[] BuildAddress(Order order)
    {
        var address = new List<string> { order.CustomerName };
        if (!string.IsNullOrWhiteSpace(order.AddressLine1)) address.Add(order.AddressLine1);
        if (!string.IsNullOrWhiteSpace(order.AddressLine2)) address.Add(order.AddressLine2);
        address.Add($"{order.City}, {order.State}, {order.PostalCode}".Trim(' ', ','));
        address.Add("IN");
        return address.ToArray();
    }

    private static string ToAmountWords(decimal amount)
    {
        var rupees = (long)Math.Floor(amount);
        var paise = (int)((amount - rupees) * 100);
        var text = $"{NumberToWords(rupees)} rupees";
        if (paise > 0) text += $" and {NumberToWords(paise)} paise";
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text) + " only";
    }

    private static string NumberToWords(long number)
    {
        if (number == 0) return "zero";
        if (number < 0) return "minus " + NumberToWords(Math.Abs(number));

        var words = "";
        if ((number / 10000000) > 0)
        {
            words += NumberToWords(number / 10000000) + " crore ";
            number %= 10000000;
        }
        if ((number / 100000) > 0)
        {
            words += NumberToWords(number / 100000) + " lakh ";
            number %= 100000;
        }
        if ((number / 1000) > 0)
        {
            words += NumberToWords(number / 1000) + " thousand ";
            number %= 1000;
        }
        if ((number / 100) > 0)
        {
            words += NumberToWords(number / 100) + " hundred ";
            number %= 100;
        }
        if (number <= 0) return words.Trim();

        var units = new[]
        {
            "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten",
            "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen"
        };
        var tens = new[] { "zero", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };
        words += number < 20
            ? units[number]
            : tens[number / 10] + (number % 10 > 0 ? "-" + units[number % 10] : "");
        return words.Trim();
    }

    private static IEnumerable<string> Wrap(string text, int maxChars)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var line = "";
        foreach (var word in words)
        {
            if ((line + " " + word).Trim().Length > maxChars)
            {
                if (!string.IsNullOrWhiteSpace(line)) yield return line;
                line = word;
            }
            else
            {
                line = (line + " " + word).Trim();
            }
        }
        if (!string.IsNullOrWhiteSpace(line)) yield return line;
    }

    private static void TextBlock(StringBuilder content, double x, double y, double width, IEnumerable<string> lines, int size)
    {
        _ = width;
        foreach (var line in lines)
        {
            Text(content, x, y, line, size);
            y -= size + 4;
        }
    }

    private static void TextBlockRight(StringBuilder content, double x, double y, IEnumerable<string> lines, int size)
    {
        foreach (var line in lines)
        {
            Text(content, x, y, line, size, alignRight: true);
            y -= size + 4;
        }
    }

    private static void Text(StringBuilder content, double x, double y, string text, int size, bool bold = false, bool alignRight = false)
    {
        text = Sanitize(text);
        var adjustedX = alignRight ? x - EstimateWidth(text, size, bold) : x;
        content.AppendLine("BT");
        content.AppendLine($"/{(bold ? "F2" : "F1")} {size} Tf");
        content.AppendLine($"{adjustedX:0.##} {y:0.##} Td");
        content.AppendLine($"({Escape(text)}) Tj");
        content.AppendLine("ET");
    }

    private static double EstimateWidth(string text, int size, bool bold) =>
        text.Length * size * (bold ? 0.56 : 0.52);

    private static void DrawRect(StringBuilder content, double x, double y, double width, double height) =>
        content.AppendLine($"{x:0.##} {y:0.##} {width:0.##} {height:0.##} re S");

    private static void DrawFilledRect(StringBuilder content, double x, double y, double width, double height, string gray)
    {
        content.AppendLine($"q {gray} g {x:0.##} {y:0.##} {width:0.##} {height:0.##} re f Q");
    }

    private static void Line(StringBuilder content, double x1, double y1, double x2, double y2) =>
        content.AppendLine($"{x1:0.##} {y1:0.##} m {x2:0.##} {y2:0.##} l S");

    private static string Money(decimal value) => $"Rs. {value:0.00}";

    private static string ProductHsn(OrderItem item) =>
        string.IsNullOrWhiteSpace(item.Product?.HsnCode) ? "-" : item.Product.HsnCode.Trim();

    private static string PaymentMode(Order order)
    {
        var value = order.PaymentType?.Name ?? order.PaymentStatus.ToString();
        return value.Contains("cash", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("cod", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("delivery", StringComparison.OrdinalIgnoreCase)
            ? "COD"
            : value.Contains("upi", StringComparison.OrdinalIgnoreCase)
                ? "UPI"
                : Shorten(value, 13);
    }

    private static string Shorten(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string Sanitize(string value) =>
        value.Replace("₹", "Rs.", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);

    private static byte[] WritePdf(IReadOnlyList<byte[]> objects)
    {
        using var stream = new MemoryStream();
        Write(stream, "%PDF-1.4\n");
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(stream.Position);
            Write(stream, $"{i + 1} 0 obj\n");
            stream.Write(objects[i], 0, objects[i].Length);
            Write(stream, "\nendobj\n");
        }

        var xrefOffset = stream.Position;
        Write(stream, $"xref\n0 {objects.Count + 1}\n");
        Write(stream, "0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
        {
            Write(stream, $"{offset:0000000000} 00000 n \n");
        }
        Write(stream, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");
        return stream.ToArray();
    }

    private static byte[] Ascii(string value) => Encoding.ASCII.GetBytes(value);

    private static byte[] Concat(params byte[][] arrays)
    {
        var result = new byte[arrays.Sum(x => x.Length)];
        var offset = 0;
        foreach (var array in arrays)
        {
            Buffer.BlockCopy(array, 0, result, offset, array.Length);
            offset += array.Length;
        }
        return result;
    }

    private static void Write(Stream stream, string value)
    {
        var bytes = Ascii(value);
        stream.Write(bytes, 0, bytes.Length);
    }
}
