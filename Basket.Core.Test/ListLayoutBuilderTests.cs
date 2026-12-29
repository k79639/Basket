using Basket.Core;

namespace Basket.Core.Test;

public class ListLayoutBuilderTests
{
    [Fact]
    public void Build_GroupsOrdersAndCounts()
    {
        var entries = new[]
        {
            new ListEntry(1, "Oat Milk", "2 cartons", ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Sharp Cheddar Block", null, ListCategory.Dairy, "Alex", true, DateTimeOffset.UtcNow),
            new ListEntry(3, "Avocados", "4", ListCategory.Produce, "Sam", false, DateTimeOffset.UtcNow),
            new ListEntry(4, "Baby Spinach", "1 tub", ListCategory.Produce, "Jordan", true, DateTimeOffset.UtcNow),
            new ListEntry(5, "Tortilla Chips", "2 bags", ListCategory.Snacks, "Maya", false, DateTimeOffset.UtcNow)
        };

        var layout = ListLayoutBuilder.Build(entries);

        Assert.Equal(3, layout.ToPickUp.Count);
        Assert.Collection(layout.ToPickUp,
            g =>
            {
                Assert.Equal(ListCategory.Produce, g.Category);
                Assert.Equal("Produce", g.Title);
                Assert.Equal(new[] { "Avocados" }, g.Items.Select(i => i.Name).ToArray());
            },
            g =>
            {
                Assert.Equal(ListCategory.Dairy, g.Category);
                Assert.Equal("Dairy & eggs", g.Title);
                Assert.Equal(new[] { "Oat Milk" }, g.Items.Select(i => i.Name).ToArray());
            },
            g =>
            {
                Assert.Equal(ListCategory.Snacks, g.Category);
                Assert.Equal("Snacks", g.Title);
                Assert.Equal(new[] { "Tortilla Chips" }, g.Items.Select(i => i.Name).ToArray());
            });

        Assert.Equal(new[] { "Baby Spinach", "Sharp Cheddar Block" }, layout.InBasket.Select(i => i.Name).ToArray());
        Assert.Equal(5, layout.TotalCount);
        Assert.Equal(2, layout.CheckedCount);
    }

    [Fact]
    public void Build_EmptyList_ReturnsZeros()
    {
        var layout = ListLayoutBuilder.Build(Array.Empty<ListEntry>());

        Assert.Empty(layout.ToPickUp);
        Assert.Empty(layout.InBasket);
        Assert.Equal(0, layout.TotalCount);
        Assert.Equal(0, layout.CheckedCount);
    }

    [Fact]
    public void Build_SortsByNameIgnoreCaseThenId()
    {
        var entries = new[]
        {
            new ListEntry(1, "banana", null, ListCategory.Produce, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Apple", null, ListCategory.Produce, "Maya", false, DateTimeOffset.UtcNow)
        };

        var layout = ListLayoutBuilder.Build(entries);

        var group = Assert.Single(layout.ToPickUp);
        Assert.Equal(new[] { "Apple", "banana" }, group.Items.Select(i => i.Name).ToArray());

        var sameName = new[]
        {
            new ListEntry(10, "Milk", null, ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Milk", null, ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow)
        };

        var layout2 = ListLayoutBuilder.Build(sameName);
        Assert.Equal(new[] { 2, 10 }, layout2.ToPickUp.Single().Items.Select(i => i.Id).ToArray());
    }

    [Fact]
    public void Build_NullList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ListLayoutBuilder.Build(null!));
    }
}
