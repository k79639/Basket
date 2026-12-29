namespace Basket.Core;

public sealed record ListEntry(
    int Id,
    string Name,
    string? Quantity,
    ListCategory Category,
    string AddedByName,
    bool IsChecked,
    DateTimeOffset AddedAt);

public sealed record ListGroup(ListCategory Category, string Title, IReadOnlyList<ListEntry> Items);

public sealed record ListLayout(
    IReadOnlyList<ListGroup> ToPickUp,
    IReadOnlyList<ListEntry> InBasket,
    int TotalCount,
    int CheckedCount);

public static class ListLayoutBuilder
{
    public static ListLayout Build(IReadOnlyList<ListEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var all = new List<ListEntry>(entries.Count);
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            all.Add(entry);
        }

        var comparer = StringComparer.OrdinalIgnoreCase;

        var toPickUp = ListCategories.All
            .Select(category =>
            {
                var items = all
                    .Where(e => !e.IsChecked && e.Category == category)
                    .OrderBy(e => e.Name, comparer)
                    .ThenBy(e => e.Id)
                    .ToList();
                return new ListGroup(category, ListCategories.DisplayName(category), items);
            })
            .Where(g => g.Items.Count > 0)
            .ToList();

        var inBasket = all
            .Where(e => e.IsChecked)
            .OrderBy(e => (int)e.Category)
            .ThenBy(e => e.Name, comparer)
            .ThenBy(e => e.Id)
            .ToList();

        return new ListLayout(toPickUp, inBasket, all.Count, inBasket.Count);
    }
}
