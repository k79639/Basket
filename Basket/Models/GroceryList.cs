namespace Basket.Models;

public class GroceryList
{
    public int Id { get; set; }

    public int GroupId { get; set; }

    public Group Group { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public string? ClosedByUserId { get; set; }

    public ApplicationUser? ClosedByUser { get; set; }

    public List<GroceryItem> Items { get; set; } = [];
}
