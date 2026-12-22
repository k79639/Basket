namespace Basket.Models;

public class Bill
{
    public int Id { get; set; }

    public int GroupId { get; set; }

    public Group Group { get; set; } = null!;

    public required string PayerUserId { get; set; }

    public ApplicationUser PayerUser { get; set; } = null!;

    public string? StoreName { get; set; }

    public DateOnly PurchasedOn { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public BillStatus Status { get; set; } = BillStatus.Draft;

    public decimal HstPercent { get; set; }

    public int? ReceiptSubtotalCents { get; set; }

    public int? ReceiptTaxCents { get; set; }

    public int? ReceiptTotalCents { get; set; }

    public DateTimeOffset? FinalizedAt { get; set; }

    public List<BillMember> Members { get; set; } = new();

    public List<BillItem> Items { get; set; } = new();
}
