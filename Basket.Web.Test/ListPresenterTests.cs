using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class ListPresenterTests
{
    [Fact]
    public void Build_DesignEntries_ProduceExpectedGroupsAndRows()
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
        var view = new ListView(1, layout, null, new[] { 1, 5 });

        var vm = ListPresenter.Build(view, hasHouse: true, notice: null);

        Assert.True(vm.HasHouse);
        Assert.Equal(3, vm.Groups.Count);

        var produce = vm.Groups[0];
        Assert.Equal("Produce", produce.Title);
        Assert.Equal("1 item", produce.CountText);
        var avocados = Assert.Single(produce.Rows);
        Assert.Equal(3, avocados.ItemId);
        Assert.Equal("Avocados", avocados.Name);
        Assert.Equal("Added by Sam", avocados.AddedByText);
        Assert.Equal("4", avocados.QuantityText);
        Assert.False(avocados.CanEdit);

        var dairy = vm.Groups[1];
        Assert.Equal("Dairy & eggs", dairy.Title);
        Assert.Equal("1 item", dairy.CountText);
        var oatMilk = Assert.Single(dairy.Rows);
        Assert.Equal(1, oatMilk.ItemId);
        Assert.Equal("Oat Milk", oatMilk.Name);
        Assert.Equal("Added by you", oatMilk.AddedByText);
        Assert.Equal("2 cartons", oatMilk.QuantityText);
        Assert.True(oatMilk.CanEdit);

        var snacks = vm.Groups[2];
        Assert.Equal("Snacks", snacks.Title);
        Assert.Equal("1 item", snacks.CountText);
        var chips = Assert.Single(snacks.Rows);
        Assert.Equal(5, chips.ItemId);
        Assert.Equal("Tortilla Chips", chips.Name);
        Assert.Equal("Added by you", chips.AddedByText);
        Assert.Equal("2 bags", chips.QuantityText);
        Assert.True(chips.CanEdit);

        Assert.Equal("2 items are already in the basket", vm.BasketNote);
        Assert.Null(vm.ClosedNote);
        Assert.False(vm.IsEmpty);
    }

    [Fact]
    public void Build_EmptyClosedList_ShowsClosedNoteAndEmptyState()
    {
        var view = new ListView(null, new ListLayout([], [], 0, 0), "Maya finished shopping on Dec 28.");

        var vm = ListPresenter.Build(view, hasHouse: true, notice: null);

        Assert.True(vm.IsEmpty);
        Assert.Equal("Maya finished shopping on Dec 28. New items go on the next list.", vm.ClosedNote);
        Assert.Null(vm.BasketNote);
    }

    [Fact]
    public void Build_NoHouse_SetsHasHouseFalse()
    {
        var view = new ListView(null, new ListLayout([], [], 0, 0), null);

        var vm = ListPresenter.Build(view, hasHouse: false, notice: null);

        Assert.False(vm.HasHouse);
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public void CategoryOptions_ReturnsAllInOrder()
    {
        var options = ListPresenter.CategoryOptions();

        Assert.Equal(11, options.Count);
        Assert.Equal("Produce", options[0].Value);
        Assert.Equal("Produce", options[0].Text);
        Assert.Equal("Meat", options[2].Value);
        Assert.Equal("Meat & fish", options[2].Text);
        Assert.Equal("PersonalCare", options[9].Value);
        Assert.Equal("Personal care", options[9].Text);
    }

    [Fact]
    public void EditForm_ReturnsNullForNotMine_AndPopulatesForMine()
    {
        var entries = new[]
        {
            new ListEntry(1, "Oat Milk", "2 cartons", ListCategory.Dairy, "Maya", false, DateTimeOffset.UtcNow),
            new ListEntry(2, "Sharp Cheddar Block", null, ListCategory.Dairy, "Alex", true, DateTimeOffset.UtcNow)
        };
        var view = new ListView(1, ListLayoutBuilder.Build(entries), null, new[] { 1 });

        var notMine = ListPresenter.EditForm(view, 2);
        Assert.Null(notMine);

        var mine = ListPresenter.EditForm(view, 1);
        Assert.NotNull(mine);
        Assert.True(mine!.IsEdit);
        Assert.Equal(1, mine.ItemId);
        Assert.Equal("Oat Milk", mine.Name);
        Assert.Equal("2 cartons", mine.Quantity);
        Assert.Equal("Dairy", mine.Category);
        Assert.Equal("Edit item", mine.Title);
    }
}
