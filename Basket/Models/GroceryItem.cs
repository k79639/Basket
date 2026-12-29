using Basket.Core;

namespace Basket.Models;

public class GroceryItem
{
    public int Id { get; set; }

    public int ListId { get; set; }

    public GroceryList List { get; set; } = null!;

    public int GroupId { get; set; }

    public Group Group { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public string DuplicateKey { get; set; } = string.Empty;

    public string? Quantity { get; set; }

    public ListCategory Category { get; set; }

    public string AddedByUserId { get; set; } = string.Empty;

    public ApplicationUser AddedByUser { get; set; } = null!;

    public DateTimeOffset AddedAt { get; set; }

    public bool IsChecked { get; set; }

    public string? CheckedByUserId { get; set; }

    public ApplicationUser? CheckedByUser { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }
}
