namespace Basket.Models;

public class BillItem
{
    public int Id { get; set; }

    public int BillId { get; set; }

    public Bill Bill { get; set; } = null!;

    public int Position { get; set; }

    public required string Name { get; set; }

    public string? RawName { get; set; }

    public int Quantity { get; set; } = 1;

    public int UnitsPerPack { get; set; } = 1;

    public int LineCents { get; set; }

    public bool HasHst { get; set; }

    public List<ItemShare> Shares { get; set; } = new();
}
