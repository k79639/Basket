using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class HouseFilterTests
{
    [Fact]
    public async Task Group1_ReturnsOnlyGroup1Rows()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(1);

        Assert.Equal(new[] { 1 }, await context.Groups.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 1 }, await context.Bills.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { "user-1" }, await context.BillMembers.Select(x => x.UserId).ToArrayAsync());
        Assert.Equal(new[] { 1 }, await context.BillItems.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { "user-1" }, await context.ItemShares.Select(x => x.UserId).ToArrayAsync());
        Assert.Equal(new[] { 1 }, await context.Payments.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 1 }, await context.GroceryLists.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 1 }, await context.GroceryItems.Select(x => x.Id).ToArrayAsync());
    }

    [Fact]
    public async Task Group2_ReturnsOnlyGroup2Rows()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(2);

        Assert.Equal(new[] { 2 }, await context.Groups.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 2 }, await context.Bills.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { "user-2" }, await context.BillMembers.Select(x => x.UserId).ToArrayAsync());
        Assert.Equal(new[] { 2 }, await context.BillItems.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { "user-2" }, await context.ItemShares.Select(x => x.UserId).ToArrayAsync());
        Assert.Equal(new[] { 2 }, await context.Payments.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 2 }, await context.GroceryLists.Select(x => x.Id).ToArrayAsync());
        Assert.Equal(new[] { 2 }, await context.GroceryItems.Select(x => x.Id).ToArrayAsync());
    }

    [Fact]
    public async Task NullGroup_ReturnsNoRows()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(null);

        Assert.Empty(await context.Groups.ToListAsync());
        Assert.Empty(await context.Bills.ToListAsync());
        Assert.Empty(await context.BillMembers.ToListAsync());
        Assert.Empty(await context.BillItems.ToListAsync());
        Assert.Empty(await context.ItemShares.ToListAsync());
        Assert.Empty(await context.Payments.ToListAsync());
        Assert.Empty(await context.GroceryLists.ToListAsync());
        Assert.Empty(await context.GroceryItems.ToListAsync());
    }

    [Fact]
    public async Task IgnoreQueryFilters_ReturnsRowsFromBothGroups()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(1);

        Assert.Equal(new[] { 1, 2 }, (await context.Groups.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, (await context.Bills.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { "user-1", "user-2" }, (await context.BillMembers.IgnoreQueryFilters().Select(x => x.UserId).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, (await context.BillItems.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { "user-1", "user-2" }, (await context.ItemShares.IgnoreQueryFilters().Select(x => x.UserId).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, (await context.Payments.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, (await context.GroceryLists.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 1, 2 }, (await context.GroceryItems.IgnoreQueryFilters().Select(x => x.Id).ToListAsync()).OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task IncludeThenInclude_ForGroup1_ReturnsOnlyGroup1ItemsAndShares()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(1);

        var bills = await context.Bills
            .Include(b => b.Items)
            .ThenInclude(i => i.Shares)
            .ToListAsync();

        var bill = Assert.Single(bills);
        Assert.Equal(1, bill.Id);

        var item = Assert.Single(bill.Items);
        Assert.Equal(1, item.Id);

        var share = Assert.Single(item.Shares);
        Assert.Equal("user-1", share.UserId);
    }

    [Fact]
    public async Task Group2BillItem_ById_ForGroup1_ReturnsNull()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using var context = fixture.CreateContext(1);

        var item = await context.BillItems.FirstOrDefaultAsync(i => i.Id == 2);

        Assert.Null(item);
    }

    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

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

        private async Task SeedAsync()
        {
            using var context = CreateContext(1);
            await context.Database.EnsureCreatedAsync();

            var group1 = new Group { Id = 1, Name = "House 1", HstPercent = 13m };
            var group2 = new Group { Id = 2, Name = "House 2", HstPercent = 13m };

            var user1 = new ApplicationUser { Id = "user-1", UserName = "user1@example.com", Email = "user1@example.com", GroupId = 1 };
            var user2 = new ApplicationUser { Id = "user-2", UserName = "user2@example.com", Email = "user2@example.com", GroupId = 2 };

            var bill1 = new Bill
            {
                Id = 1,
                GroupId = 1,
                PayerUserId = "user-1",
                PurchasedOn = new DateOnly(2026, 1, 1),
                CreatedAt = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero),
                Status = BillStatus.Draft,
                HstPercent = 13m
            };
            var bill2 = new Bill
            {
                Id = 2,
                GroupId = 2,
                PayerUserId = "user-2",
                PurchasedOn = new DateOnly(2026, 1, 2),
                CreatedAt = new DateTimeOffset(2026, 1, 2, 12, 0, 0, TimeSpan.Zero),
                Status = BillStatus.Draft,
                HstPercent = 13m
            };

            var member1 = new BillMember { BillId = 1, UserId = "user-1" };
            var member2 = new BillMember { BillId = 2, UserId = "user-2" };

            var item1 = new BillItem { Id = 1, BillId = 1, Position = 1, Name = "Milk", LineCents = 500, Quantity = 1, UnitsPerPack = 1, HasHst = true };
            var item2 = new BillItem { Id = 2, BillId = 2, Position = 1, Name = "Bread", LineCents = 300, Quantity = 1, UnitsPerPack = 1, HasHst = false };

            var share1 = new ItemShare { BillItemId = 1, UserId = "user-1", Units = 1, ItemCents = 500, TaxCents = 65 };
            var share2 = new ItemShare { BillItemId = 2, UserId = "user-2", Units = 1, ItemCents = 300, TaxCents = 0 };

            var list1 = new GroceryList { Id = 1, GroupId = 1, CreatedAt = new DateTimeOffset(2026, 1, 5, 12, 0, 0, TimeSpan.Zero) };
            var list2 = new GroceryList { Id = 2, GroupId = 2, CreatedAt = new DateTimeOffset(2026, 1, 6, 12, 0, 0, TimeSpan.Zero) };

            var gItem1 = new GroceryItem
            {
                Id = 1,
                ListId = 1,
                GroupId = 1,
                Name = "Milk",
                DuplicateKey = "milk",
                Category = Basket.Core.ListCategory.Dairy,
                AddedByUserId = "user-1",
                AddedAt = new DateTimeOffset(2026, 1, 5, 12, 0, 0, TimeSpan.Zero)
            };
            var gItem2 = new GroceryItem
            {
                Id = 2,
                ListId = 2,
                GroupId = 2,
                Name = "Bread",
                DuplicateKey = "bread",
                Category = Basket.Core.ListCategory.Bakery,
                AddedByUserId = "user-2",
                AddedAt = new DateTimeOffset(2026, 1, 6, 12, 0, 0, TimeSpan.Zero)
            };

            context.Groups.AddRange(group1, group2);
            context.Users.AddRange(user1, user2);
            context.Bills.AddRange(bill1, bill2);
            context.BillMembers.AddRange(member1, member2);
            context.BillItems.AddRange(item1, item2);
            context.ItemShares.AddRange(share1, share2);
            context.GroceryLists.AddRange(list1, list2);
            context.GroceryItems.AddRange(gItem1, gItem2);
            context.Payments.AddRange(
                new Payment
                {
                    Id = 1,
                    GroupId = 1,
                    FromUserId = "user-1",
                    ToUserId = "user-1",
                    Cents = 100,
                    CreatedAt = new DateTimeOffset(2026, 1, 3, 12, 0, 0, TimeSpan.Zero),
                    IdempotencyKey = "key-group-1"
                },
                new Payment
                {
                    Id = 2,
                    GroupId = 2,
                    FromUserId = "user-2",
                    ToUserId = "user-2",
                    Cents = 200,
                    CreatedAt = new DateTimeOffset(2026, 1, 4, 12, 0, 0, TimeSpan.Zero),
                    IdempotencyKey = "key-group-2"
                });

            await context.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
