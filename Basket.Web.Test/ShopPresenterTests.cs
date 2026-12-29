using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class ShopPresenterTests
{
    [Fact]
    public void Build_DesignEntries_ProduceExpectedShopPage()
    {
        var entries = new[]
        {
            new ListEntry(1, "Oat Milk", "2 cartons", ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Sharp Cheddar Block", null, ListCategory.Dairy, "Alex", true, DateTimeOffset.UtcNow),
            new ListEntry(3, "Avocados", "4", ListCategory.Produce, "Sam", false, DateTimeOffset.UtcNow),
            new ListEntry(4, "Baby Spinach", "1 tub", ListCategory.Produce, "Jordan", true, DateTimeOffset.UtcNow),
            new ListEntry(5, "Tortilla Chips", "2 bags", ListCategory.Snacks, "Maya", false, DateTimeOffset.UtcNow)
        };

        var view = new ListView(1, ListLayoutBuilder.Build(entries), null, new[] { 1, 5 });

        var vm = ShopPresenter.Build(view, "maya");

        Assert.Equal("2 of 5 in basket", vm.ProgressText);
        Assert.False(vm.IsEmpty);
        Assert.False(vm.AllPicked);
        Assert.True(vm.CanFinish);
        Assert.Equal("2 picked up. 3 not picked up will move to the next list.", vm.FinishText);

        Assert.Collection(vm.ToPickUp,
            g =>
            {
                Assert.Equal("Produce", g.Title);
                var row = Assert.Single(g.Rows);
                Assert.Equal(3, row.ItemId);
                Assert.Equal("Avocados · 4", row.Text);
                Assert.Equal("Added by Sam", row.SubText);
                Assert.False(row.IsChecked);
                Assert.Equal("Mark Avocados as picked up", row.AriaLabel);
            },
            g =>
            {
                Assert.Equal("Dairy & eggs", g.Title);
                var row = Assert.Single(g.Rows);
                Assert.Equal("Oat Milk · 2 cartons", row.Text);
                Assert.Equal("Added by you", row.SubText);
            },
            g =>
            {
                Assert.Equal("Snacks", g.Title);
                var row = Assert.Single(g.Rows);
                Assert.Equal("Tortilla Chips · 2 bags", row.Text);
                Assert.Equal("Added by you", row.SubText);
            });

        Assert.Collection(vm.InBasket,
            row =>
            {
                Assert.Equal(4, row.ItemId);
                Assert.Equal("Baby Spinach · 1 tub", row.Text);
                Assert.Equal("Produce · Added by Jordan", row.SubText);
                Assert.True(row.IsChecked);
                Assert.Equal("Put Baby Spinach back on the list", row.AriaLabel);
            },
            row =>
            {
                Assert.Equal(2, row.ItemId);
                Assert.Equal("Sharp Cheddar Block", row.Text);
                Assert.Equal("Dairy & eggs · Added by Alex", row.SubText);
                Assert.True(row.IsChecked);
            });
    }

    [Fact]
    public void Build_AllPicked_ShowsAllPickedAndNothingLeft()
    {
        var entries = new[]
        {
            new ListEntry(1, "Oat Milk", "2 cartons", ListCategory.Dairy, "Maya", true, DateTimeOffset.UtcNow),
            new ListEntry(2, "Sharp Cheddar Block", null, ListCategory.Dairy, "Alex", true, DateTimeOffset.UtcNow),
            new ListEntry(3, "Avocados", "4", ListCategory.Produce, "Sam", true, DateTimeOffset.UtcNow),
            new ListEntry(4, "Baby Spinach", "1 tub", ListCategory.Produce, "Jordan", true, DateTimeOffset.UtcNow),
            new ListEntry(5, "Tortilla Chips", "2 bags", ListCategory.Snacks, "Maya", true, DateTimeOffset.UtcNow)
        };

        var view = new ListView(1, ListLayoutBuilder.Build(entries), null, new[] { 1, 5 });

        var vm = ShopPresenter.Build(view, "maya");

        Assert.True(vm.AllPicked);
        Assert.True(vm.CanFinish);
        Assert.False(vm.IsEmpty);
        Assert.Equal("5 of 5 in basket", vm.ProgressText);
        Assert.Equal("5 picked up. Nothing is left to move.", vm.FinishText);
        Assert.Empty(vm.ToPickUp);
        Assert.Equal(5, vm.InBasket.Count);
    }

    [Fact]
    public void Build_NothingTicked_CannotFinish()
    {
        var entries = new[]
        {
            new ListEntry(1, "Oat Milk", "2 cartons", ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Sharp Cheddar Block", null, ListCategory.Dairy, "Alex", false, DateTimeOffset.UtcNow)
        };

        var view = new ListView(1, ListLayoutBuilder.Build(entries), null, new[] { 1 });

        var vm = ShopPresenter.Build(view, "maya");

        Assert.False(vm.CanFinish);
        Assert.False(vm.AllPicked);
        Assert.Equal(string.Empty, vm.FinishText);
        Assert.Equal("0 of 2 in basket", vm.ProgressText);
    }

    [Fact]
    public void Build_EmptyList_IsEmpty()
    {
        var view = new ListView(null, new ListLayout([], [], 0, 0), null, Array.Empty<int>());

        var vm = ShopPresenter.Build(view, "maya");

        Assert.True(vm.IsEmpty);
        Assert.False(vm.AllPicked);
        Assert.False(vm.CanFinish);
        Assert.Equal("Nothing on the list", vm.ProgressText);
        Assert.Equal(string.Empty, vm.FinishText);
        Assert.Empty(vm.ToPickUp);
        Assert.Empty(vm.InBasket);
    }
}
