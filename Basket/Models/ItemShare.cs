namespace Basket.Models;

public class ItemShare
{
    public int BillItemId { get; set; }

    public BillItem BillItem { get; set; } = null!;

    public required string UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public int Units { get; set; }

    public int ItemCents { get; set; }

    public int TaxCents { get; set; }
}
