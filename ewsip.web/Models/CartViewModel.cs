namespace ewsip.web.Models;

public class CartViewModel
{
    public List<CartLineViewModel> Items { get; set; } = new();
    public decimal TotalAmount => Items.Sum(x => x.TotalPrice);
    public int TotalItems => Items.Sum(x => x.Quantity);
}
