using Basket.Core;
using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class GroceryListServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Add_FirstItemCreatesOpenList_AndGetReturnsLayout()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var result = await service.AddItemAsync("maya", "Oat Milk", "2 cartons", "Dairy");

        Assert.Equal(DraftStatus.Ok, result.Status);
        var view = await service.GetOpenListAsync("maya");
        Assert.NotNull(view.ListId);
        Assert.Equal(1, view.Layout.TotalCount);
        Assert.Equal(0, view.Layout.CheckedCount);
        Assert.Null(view.LastClosedNote);
        var group = Assert.Single(view.Layout.ToPickUp);
        Assert.Equal("Dairy & eggs", group.Title);
        var item = Assert.Single(group.Items);
        Assert.Equal("Oat Milk", item.Name);
        Assert.Equal("2 cartons", item.Quantity);
        Assert.Equal("Maya", item.AddedByName);
        Assert.False(item.IsChecked);
    }

    [Fact]
    public async Task Add_SecondItemGoesOnSameList_AndNameNormalized()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.AddItemAsync("maya", "Milk", null, "Dairy");
            var second = await service.AddItemAsync("maya", " oat   milk2 ", null, "Dairy");
            Assert.Equal(DraftStatus.Ok, second.Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.AddItemAsync("alex", " Bananas  ", "  2   bunches ", "Produce");
            var view = await service.GetOpenListAsync("maya");
            Assert.Equal(3, view.Layout.TotalCount);
            var item = await context.GroceryItems.AsNoTracking().FirstAsync(i => i.Name == "Bananas");
            Assert.Equal("bananas", item.DuplicateKey);
            Assert.Equal("2 bunches", item.Quantity);
        }
    }

    [Fact]
    public async Task Add_InvalidCases_AndDuplicateMessage()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.AddItemAsync("maya", "Oat Milk", null, "Dairy");

            Assert.Equal("Type the item name.", (await service.AddItemAsync("maya", "  ", null, "Dairy")).Error);
            Assert.Equal("Keep the name under 100 characters.", (await service.AddItemAsync("maya", new string('a', 101), null, "Dairy")).Error);
            Assert.Equal("Keep the quantity under 30 characters.", (await service.AddItemAsync("maya", "Milk", new string('b', 31), "Dairy")).Error);
            Assert.Equal("Pick a category.", (await service.AddItemAsync("maya", "Milk", null, "Nope")).Error);
            Assert.Equal("Already on the list (added by Maya).", (await service.AddItemAsync("alex", "oat milk", null, "Dairy")).Error);
        }

        using (var context = fixture.CreateContext(null))
        {
            var service = fixture.CreateService(context, null);
            Assert.Equal("You are not in a house.", (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Error);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal("You are not in a house.", (await service.AddItemAsync("x", "Milk", null, "Dairy")).Error);
        }
    }

    [Fact]
    public async Task Update_OwnerCanChange_OthersNotFound_DuplicateAndSameNameCase()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int itemId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            itemId = (await service.AddItemAsync("maya", "Oat Milk", "2", "Dairy")).Value;
            await service.AddItemAsync("maya", "Bananas", null, "Produce");

            var updated = await service.UpdateItemAsync("maya", itemId, "Oat Milk ", "3 cartons", "Pantry");
            Assert.Equal(DraftStatus.Ok, updated.Status);

            var notOwner = await service.UpdateItemAsync("alex", itemId, "X", null, "Dairy");
            Assert.Equal(DraftStatus.NotFound, notOwner.Status);

            var dup = await service.UpdateItemAsync("maya", itemId, "bananas", null, "Pantry");
            Assert.Equal(DraftStatus.Invalid, dup.Status);
            Assert.Contains("Already on the list", dup.Error);

            var sameCase = await service.UpdateItemAsync("maya", itemId, "OAT MILK", null, "Pantry");
            Assert.Equal(DraftStatus.Ok, sameCase.Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.NotFound, (await service.UpdateItemAsync("maya", 999, "X", null, "Dairy")).Status);
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            Assert.Equal(DraftStatus.NotFound, (await service.UpdateItemAsync("x", itemId, "X", null, "Dairy")).Status);
        }
    }

    [Fact]
    public async Task Delete_OwnerOnly_LastItemKeepsEmptyListOpen()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var id = (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Value;

            Assert.Equal(DraftStatus.NotFound, (await service.DeleteItemAsync("alex", id)).Status);
            Assert.Equal(DraftStatus.Ok, (await service.DeleteItemAsync("maya", id)).Status);

            var view = await service.GetOpenListAsync("maya");
            Assert.NotNull(view.ListId);
            Assert.Empty(view.Layout.ToPickUp);
            Assert.Empty(view.Layout.InBasket);
            Assert.Equal(0, view.Layout.TotalCount);
        }
    }

    [Fact]
    public async Task SetChecked_AnyHouseUser_ClearsAndIsIdempotent()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int id;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            id = (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Value;

            var checkedResult = await service.SetCheckedAsync("alex", id, true);
            Assert.Equal(DraftStatus.Ok, checkedResult.Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var item = await context.GroceryItems.AsNoTracking().FirstAsync(i => i.Id == id);
            Assert.True(item.IsChecked);
            Assert.Equal("alex", item.CheckedByUserId);
            Assert.Equal(Now, item.CheckedAt);

            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.Ok, (await service.SetCheckedAsync("alex", id, true)).Status);
            Assert.Equal(DraftStatus.Ok, (await service.SetCheckedAsync("maya", id, false)).Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var item = await context.GroceryItems.AsNoTracking().FirstAsync(i => i.Id == id);
            Assert.False(item.IsChecked);
            Assert.Null(item.CheckedByUserId);
            Assert.Null(item.CheckedAt);
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            Assert.Equal(DraftStatus.NotFound, (await service.SetCheckedAsync("x", id, true)).Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.NotFound, (await service.SetCheckedAsync("maya", 999, true)).Status);
        }
    }

    [Fact]
    public async Task Layout_FromService_MatchesDesignOrder()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.AddItemAsync("maya", "Oat Milk", "2 cartons", "Dairy");
            var cheddar = (await service.AddItemAsync("alex", "Sharp Cheddar Block", null, "Dairy")).Value;
            await service.AddItemAsync("jordan", "Avocados", "4", "Produce");
            var spinach = (await service.AddItemAsync("jordan", "Baby Spinach", "1 tub", "Produce")).Value;
            await service.AddItemAsync("maya", "Tortilla Chips", "2 bags", "Snacks");

            await service.SetCheckedAsync("alex", cheddar, true);
            await service.SetCheckedAsync("maya", spinach, true);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var view = await service.GetOpenListAsync("maya");

            Assert.Equal(3, view.Layout.ToPickUp.Count);
            Assert.Collection(view.Layout.ToPickUp,
                g => { Assert.Equal("Produce", g.Title); Assert.Equal(new[] { "Avocados" }, g.Items.Select(i => i.Name).ToArray()); },
                g => { Assert.Equal("Dairy & eggs", g.Title); Assert.Equal(new[] { "Oat Milk" }, g.Items.Select(i => i.Name).ToArray()); },
                g => { Assert.Equal("Snacks", g.Title); Assert.Equal(new[] { "Tortilla Chips" }, g.Items.Select(i => i.Name).ToArray()); });
            Assert.Equal(new[] { "Baby Spinach", "Sharp Cheddar Block" }, view.Layout.InBasket.Select(i => i.Name).ToArray());
        }
    }

    [Fact]
    public async Task Finish_MovesUntickedToNewList_AndAllowsSameNameAgain()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int oldListId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var milk = (await service.AddItemAsync("maya", "Oat Milk", null, "Dairy")).Value;
            await service.AddItemAsync("alex", "Bananas", null, "Produce");
            await service.AddItemAsync("jordan", "Chips", null, "Snacks");
            await service.SetCheckedAsync("maya", milk, true);

            var viewBefore = await service.GetOpenListAsync("maya");
            oldListId = viewBefore.ListId!.Value;

            var finish = await service.FinishShoppingAsync("maya");
            Assert.Equal(DraftStatus.Ok, finish.Status);
            Assert.Equal(2, finish.Value);
        }

        using (var context = fixture.CreateContext(1))
        {
            var oldList = await context.GroceryLists.AsNoTracking().FirstAsync(l => l.Id == oldListId);
            Assert.Equal(Now, oldList.ClosedAt);
            Assert.Equal("maya", oldList.ClosedByUserId);
            var oldItems = await context.GroceryItems.AsNoTracking().Where(i => i.ListId == oldListId).ToListAsync();
            Assert.Single(oldItems);
            Assert.Equal("Oat Milk", oldItems[0].Name);
            Assert.True(oldItems[0].IsChecked);

            var openLists = await context.GroceryLists.AsNoTracking().Where(l => l.ClosedAt == null).ToListAsync();
            var newList = Assert.Single(openLists);
            Assert.NotEqual(oldListId, newList.Id);
            var moved = await context.GroceryItems.AsNoTracking().Where(i => i.ListId == newList.Id).OrderBy(i => i.Name).ToListAsync();
            Assert.Equal(new[] { "Bananas", "Chips" }, moved.Select(i => i.Name).ToArray());

            var service = fixture.CreateService(context, 1);
            var view = await service.GetOpenListAsync("maya");
            Assert.Equal(newList.Id, view.ListId);
            Assert.Equal(2, view.Layout.TotalCount);

            var addSame = await service.AddItemAsync("maya", "Oat Milk", null, "Dairy");
            Assert.Equal(DraftStatus.Ok, addSame.Status);
        }
    }

    [Fact]
    public async Task Finish_InvalidWhenNoTickedOrNoOpenList()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal("Tick at least one item first.", (await service.FinishShoppingAsync("maya")).Error);

            await service.AddItemAsync("maya", "Milk", null, "Dairy");
            Assert.Equal("Tick at least one item first.", (await service.FinishShoppingAsync("maya")).Error);
        }
    }

    [Fact]
    public async Task Finish_AllTicked_ReturnsZeroAndNoNewList()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var milk = (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Value;
            var bread = (await service.AddItemAsync("maya", "Bread", null, "Bakery")).Value;
            await service.SetCheckedAsync("maya", milk, true);
            await service.SetCheckedAsync("alex", bread, true);

            var result = await service.FinishShoppingAsync("maya");
            Assert.Equal(DraftStatus.Ok, result.Status);
            Assert.Equal(0, result.Value);
        }

        using (var context = fixture.CreateContext(1))
        {
            Assert.Empty(await context.GroceryLists.AsNoTracking().Where(l => l.ClosedAt == null).ToListAsync());
            var service = fixture.CreateService(context, 1);
            var view = await service.GetOpenListAsync("maya");
            Assert.Null(view.ListId);
            Assert.Equal("Maya finished shopping on Dec 28.", view.LastClosedNote);

            var add = await service.AddItemAsync("maya", "Apples", null, "Produce");
            Assert.Equal(DraftStatus.Ok, add.Status);
        }
    }

    [Fact]
    public async Task LastClosedNote_ShowsWhenOpenListEmptyOrMissing()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var milk = (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Value;
            await service.SetCheckedAsync("maya", milk, true);
            await service.FinishShoppingAsync("maya");
            // no new list exists
            var view = await service.GetOpenListAsync("maya");
            Assert.Null(view.ListId);
            Assert.Equal("Maya finished shopping on Dec 28.", view.LastClosedNote);

            // create empty open list by adding and deleting
            var id = (await service.AddItemAsync("maya", "Bread", null, "Bakery")).Value;
            await service.DeleteItemAsync("maya", id);
            var view2 = await service.GetOpenListAsync("maya");
            Assert.NotNull(view2.ListId);
            Assert.Equal(0, view2.Layout.TotalCount);
            Assert.Equal("Maya finished shopping on Dec 28.", view2.LastClosedNote);
        }
    }

    [Fact]
    public async Task HouseRules_Group2CannotSeeGroup1_NullGroupEmptyOrInvalid_OnlyOneOpenList()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.AddItemAsync("maya", "Milk", null, "Dairy");
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            var view = await service.GetOpenListAsync("x");
            Assert.Null(view.ListId);
            Assert.Equal(0, view.Layout.TotalCount);
        }

        using (var context = fixture.CreateContext(null))
        {
            var service = fixture.CreateService(context, null);
            var view = await service.GetOpenListAsync("maya");
            Assert.Null(view.ListId);
            Assert.Empty(view.Layout.ToPickUp);
            Assert.Null(view.LastClosedNote);
            Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.UpdateItemAsync("maya", 1, "X", null, "Dairy")).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.DeleteItemAsync("maya", 1)).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.SetCheckedAsync("maya", 1, true)).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.FinishShoppingAsync("maya")).Status);
        }

        await using var fixture2 = await TestFixture.CreateAsync();
        using (var context = fixture2.CreateContext(1))
        {
            context.GroceryLists.Add(new GroceryList { GroupId = 1, CreatedAt = Now });
            await context.SaveChangesAsync();
            context.GroceryLists.Add(new GroceryList { GroupId = 1, CreatedAt = Now.AddMinutes(1) });
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task GetOpenList_MyItemIds_OnlyForCurrentUser_EmptyListHasNone()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int mayaMilk;
        int alexBananas;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            mayaMilk = (await service.AddItemAsync("maya", "Milk", null, "Dairy")).Value;
            alexBananas = (await service.AddItemAsync("alex", "Bananas", null, "Produce")).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            var mayaView = await fixture.CreateService(context, 1).GetOpenListAsync("maya");
            Assert.Equal(new[] { mayaMilk }, mayaView.MyItemIds.OrderBy(x => x).ToArray());

            var alexView = await fixture.CreateService(context, 1).GetOpenListAsync("alex");
            Assert.Equal(new[] { alexBananas }, alexView.MyItemIds.OrderBy(x => x).ToArray());
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            await service.DeleteItemAsync("maya", mayaMilk);
            await service.DeleteItemAsync("alex", alexBananas);
            var view = await service.GetOpenListAsync("maya");
            Assert.NotNull(view.ListId);
            Assert.Empty(view.MyItemIds);
        }
    }


    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = Now;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public FakeTimeProvider Time { get; } = new();

        private TestFixture(SqliteConnection connection)
        {
            _connection = connection;
        }

        public static async Task<TestFixture> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();
            var fixture = new TestFixture(connection);
            await fixture.SeedAsync();
            return fixture;
        }

        public ApplicationDbContext CreateContext(int? groupId)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;
            return new ApplicationDbContext(options, new FakeCurrentGroup { GroupId = groupId });
        }

        public GroceryListService CreateService(ApplicationDbContext context, int? groupId)
        {
            return new GroceryListService(context, new FakeCurrentGroup { GroupId = groupId }, Time);
        }

        private async Task SeedAsync()
        {
            using var context = CreateContext(1);
            await context.Database.EnsureCreatedAsync();

            context.Groups.AddRange(
                new Group { Id = 1, Name = "House 1", HstPercent = 13m },
                new Group { Id = 2, Name = "House 2", HstPercent = 13m });

            context.Users.AddRange(
                new ApplicationUser { Id = "maya", UserName = "maya@example.com", Email = "maya@example.com", DisplayName = "Maya", GroupId = 1 },
                new ApplicationUser { Id = "alex", UserName = "alex@example.com", Email = "alex@example.com", DisplayName = "Alex", GroupId = 1 },
                new ApplicationUser { Id = "jordan", UserName = "jordan@example.com", Email = "jordan@example.com", DisplayName = "Jordan", GroupId = 1 },
                new ApplicationUser { Id = "x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "X", GroupId = 2 });

            await context.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
