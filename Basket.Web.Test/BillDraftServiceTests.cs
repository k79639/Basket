using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class BillDraftServiceTests
{
    [Fact]
    public async Task CreateDraft_OrdersMembersAndCopiesGroupHst()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var result = await service.CreateDraftAsync("user-a-b", "  Metro  ", fixture.Today, new[] { "user-a-c", "user-a-a" });

        Assert.Equal(DraftStatus.Ok, result.Status);
        var draft = await service.GetDraftAsync("user-a-b", result.Value);

        Assert.Equal(DraftStatus.Ok, draft.Status);
        Assert.NotNull(draft.Value);
        Assert.Equal("Metro", draft.Value.StoreName);
        Assert.Equal(13m, draft.Value.HstPercent);
        Assert.Equal(BillStatus.Draft, (await context.Bills.AsNoTracking().FirstAsync(b => b.Id == result.Value)).Status);
        Assert.Equal(new[] { "user-a-b", "user-a-a", "user-a-c" }, draft.Value.Members.Select(m => m.UserId).ToArray());
        Assert.True(draft.Value.Members[0].IsPayer);
        Assert.False(draft.Value.Members[1].IsPayer);
        Assert.False(draft.Value.Members[2].IsPayer);
    }

    [Fact]
    public async Task CreateDraft_InvalidCases()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-x" })).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", "", fixture.Today, new[] { "user-a-b" })).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", new string('s', 101), fixture.Today, new[] { "user-a-b" })).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today.AddDays(3), new[] { "user-a-b" })).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today.AddYears(-2), new[] { "user-a-b" })).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-x", "Store", fixture.Today, new[] { "user-x" })).Status);
        }

        using (var context = fixture.CreateContext(null))
        {
            var service = fixture.CreateService(context, null);
            Assert.Equal(DraftStatus.Invalid, (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b" })).Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            for (var i = 0; i < 5; i++)
            {
                var created = await service.CreateDraftAsync("user-a-b", "Store " + i, fixture.Today, new[] { "user-a-b" });
                Assert.Equal(DraftStatus.Ok, created.Status);
            }

            var sixth = await service.CreateDraftAsync("user-a-b", "Store 6", fixture.Today, new[] { "user-a-b" });
            Assert.Equal(DraftStatus.Invalid, sixth.Status);
            Assert.Contains("5 drafts", sixth.Error);
        }
    }

    [Fact]
    public async Task OtherUserOrHouse_GetsNotFound()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int draftId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-c" })).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.NotFound, (await service.GetDraftAsync("user-a-a", draftId)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.AddItemAsync("user-a-a", draftId, ValidItem())).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.UpdateItemAsync("user-a-a", draftId, 1, ValidItem())).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.DeleteItemAsync("user-a-a", draftId, 1)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.DeleteDraftAsync("user-a-a", draftId)).Status);
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            Assert.Equal(DraftStatus.NotFound, (await service.GetDraftAsync("user-x", draftId)).Status);
        }
    }

    [Fact]
    public async Task FinalizedBill_IsLocked()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        Assert.Equal(DraftStatus.Locked, (await service.AddItemAsync("user-a-a", fixture.FinalizedBillId, ValidItem())).Status);
        Assert.Equal(DraftStatus.Locked, (await service.UpdateItemAsync("user-a-a", fixture.FinalizedBillId, 1, ValidItem())).Status);
        Assert.Equal(DraftStatus.Locked, (await service.DeleteItemAsync("user-a-a", fixture.FinalizedBillId, 1)).Status);
        Assert.Equal(DraftStatus.Locked, (await service.DeleteDraftAsync("user-a-a", fixture.FinalizedBillId)).Status);
    }

    [Fact]
    public async Task AddItem_PositionsAndValidation()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b" })).Value;

        var i1 = await service.AddItemAsync("user-a-b", draftId, ValidItem("A"));
        var i2 = await service.AddItemAsync("user-a-b", draftId, ValidItem("B"));
        var i3 = await service.AddItemAsync("user-a-b", draftId, ValidItem("C"));

        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        Assert.Equal(new[] { 1, 2, 3 }, draft.Items.Select(i => i.Position).ToArray());
        Assert.Equal(new[] { i1.Value, i2.Value, i3.Value }, draft.Items.Select(i => i.ItemId).ToArray());

        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem(name: ""))).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem() with { Quantity = 0 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem() with { UnitsPerPack = 0 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem() with { Quantity = 500, UnitsPerPack = 2 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem() with { LineCents = -1 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem() with { LineCents = 100_000_000 })).Status);

        for (var i = draft.Items.Count; i < 200; i++)
        {
            var added = await service.AddItemAsync("user-a-b", draftId, ValidItem("N" + i));
            Assert.Equal(DraftStatus.Ok, added.Status);
        }

        Assert.Equal(DraftStatus.Invalid, (await service.AddItemAsync("user-a-b", draftId, ValidItem("Too many"))).Status);
    }

    [Fact]
    public async Task Recalculate_UpdatesShares_AndDeleteItemRemovesThem()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int draftId;
        int item1Id;
        int item2Id;
        int item3Id;

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c" })).Value;
            item1Id = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 1000, true))).Value;
            item2Id = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Bread", null, 1, 1, 500, false))).Value;
            item3Id = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Chips", null, 1, 1, 300, true))).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            foreach (var itemId in new[] { item1Id, item2Id, item3Id })
            {
                context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-b", Units = 1, ItemCents = 0, TaxCents = 0 });
                context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-a", Units = 1, ItemCents = 0, TaxCents = 0 });
                context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-c", Units = 1, ItemCents = 0, TaxCents = 0 });
            }
            await context.SaveChangesAsync();
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var updated = await service.UpdateItemAsync("user-a-b", draftId, item1Id, new NewItem("Milk", null, 1, 1, 2000, true));
            Assert.Equal(DraftStatus.Ok, updated.Status);

            var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            Assert.Equal(draft.Calc.GrandTotalCents, draft.Calc.AssignedCents);
            var milk = draft.Items.Single(i => i.ItemId == item1Id);
            Assert.Equal(2000, milk.LineCents);
            Assert.Equal(260, milk.TaxCents);
            Assert.True(milk.IsSplit);

            var milkShares = await context.ItemShares.Where(s => s.BillItemId == item1Id).OrderBy(s => s.UserId).ToListAsync();
            Assert.Equal(2000, milkShares.Sum(s => s.ItemCents));
            Assert.Equal(260, milkShares.Sum(s => s.TaxCents));
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var deleted = await service.DeleteItemAsync("user-a-b", draftId, item2Id);
            Assert.Equal(DraftStatus.Ok, deleted.Status);

            var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            Assert.DoesNotContain(draft.Items, i => i.ItemId == item2Id);
            Assert.Equal(draft.Calc.GrandTotalCents, draft.Calc.AssignedCents);
            Assert.Empty(await context.ItemShares.Where(s => s.BillItemId == item2Id).ToListAsync());
            Assert.NotEmpty(await context.ItemShares.Where(s => s.BillItemId == item1Id).ToListAsync());
        }
    }

    [Fact]
    public async Task UpdateItem_UnitChangeClearsShares_NameOrPriceKeepsShares()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int draftId;
        int itemId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a" })).Value;
            itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 2, 1000, false))).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-b", Units = 1, ItemCents = 500, TaxCents = 0 });
            context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-a", Units = 1, ItemCents = 500, TaxCents = 0 });
            await context.SaveChangesAsync();
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var changedName = await service.UpdateItemAsync("user-a-b", draftId, itemId, new NewItem("Milk 2L", null, 1, 2, 1000, false));
            Assert.Equal(DraftStatus.Ok, changedName.Status);
            var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            var item = Assert.Single(draft.Items);
            Assert.True(item.IsSplit);
            Assert.Equal(new[] { 1, 1 }, item.Units);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var changedPrice = await service.UpdateItemAsync("user-a-b", draftId, itemId, new NewItem("Milk 2L", null, 1, 2, 1200, false));
            Assert.Equal(DraftStatus.Ok, changedPrice.Status);
            var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            var item = Assert.Single(draft.Items);
            Assert.True(item.IsSplit);
            Assert.Equal(1200, item.LineCents);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var changedUnits = await service.UpdateItemAsync("user-a-b", draftId, itemId, new NewItem("Milk 2L", null, 2, 2, 1200, false));
            Assert.Equal(DraftStatus.Ok, changedUnits.Status);
            var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            var item = Assert.Single(draft.Items);
            Assert.False(item.IsSplit);
            Assert.Equal(new[] { 0, 0 }, item.Units);
            Assert.Empty(await context.ItemShares.Where(s => s.BillItemId == itemId).ToListAsync());
        }
    }

    [Fact]
    public async Task DeleteDraft_RemovesRelatedRows()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int draftId;
        int itemId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a" })).Value;
            itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 1000, false))).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            context.ItemShares.Add(new ItemShare { BillItemId = itemId, UserId = "user-a-b", Units = 1, ItemCents = 1000, TaxCents = 0 });
            await context.SaveChangesAsync();
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var deleted = await service.DeleteDraftAsync("user-a-b", draftId);
            Assert.Equal(DraftStatus.Ok, deleted.Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            Assert.Empty(await context.Bills.IgnoreQueryFilters().Where(b => b.Id == draftId).ToListAsync());
            Assert.Empty(await context.BillMembers.IgnoreQueryFilters().Where(m => m.BillId == draftId).ToListAsync());
            Assert.Empty(await context.BillItems.IgnoreQueryFilters().Where(i => i.BillId == draftId).ToListAsync());
            Assert.Empty(await context.ItemShares.IgnoreQueryFilters().Where(s => s.BillItemId == itemId).ToListAsync());
        }
    }

    [Fact]
    public async Task ListDrafts_ReturnsOnlyOwnDraftsNewestFirst()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using (var context = fixture.CreateContext(1))
        {
            fixture.Time.SetUtcNow(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
            var service = fixture.CreateService(context, 1);
            var b1 = (await service.CreateDraftAsync("user-a-b", "Older", fixture.Today, new[] { "user-a-b" })).Value;
            fixture.Time.SetUtcNow(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero));
            var b2 = (await service.CreateDraftAsync("user-a-b", "Newer", fixture.Today, new[] { "user-a-b" })).Value;
            await service.CreateDraftAsync("user-a-a", "Mine", fixture.Today, new[] { "user-a-a" });

            var drafts = await service.ListDraftsAsync("user-a-b");

            Assert.Equal(new[] { b2, b1 }, drafts.Select(d => d.BillId).ToArray());
            Assert.All(drafts, d => Assert.NotEqual("Mine", d.StoreName));
        }
    }

    private static NewItem ValidItem(string name = "Milk")
    {
        return new NewItem(name, null, 1, 1, 500, false);
    }

    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);
        public void SetUtcNow(DateTimeOffset value) => _utcNow = value;
        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public TestTimeProvider Time { get; } = new();
        public DateOnly Today => DateOnly.FromDateTime(Time.GetUtcNow().UtcDateTime);
        public int FinalizedBillId { get; private set; }

        private TestFixture(SqliteConnection connection)
        {
            _connection = connection;
        }

        public static async Task<TestFixture> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();
            // EF Core with SQLite needs FK enforcement for cascade behavior.
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA foreign_keys = ON;";
                await cmd.ExecuteNonQueryAsync();
            }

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

        public BillDraftService CreateService(ApplicationDbContext context, int? groupId)
        {
            return new BillDraftService(context, new FakeCurrentGroup { GroupId = groupId }, Time);
        }

        private async Task SeedAsync()
        {
            using var context = CreateContext(1);
            await context.Database.EnsureCreatedAsync();

            context.Groups.AddRange(
                new Group { Id = 1, Name = "House 1", HstPercent = 13m },
                new Group { Id = 2, Name = "House 2", HstPercent = 13m });

            context.Users.AddRange(
                new ApplicationUser { Id = "user-a-a", UserName = "alex@example.com", Email = "alex@example.com", DisplayName = "Alex", GroupId = 1 },
                new ApplicationUser { Id = "user-a-b", UserName = "maya@example.com", Email = "maya@example.com", DisplayName = "Maya", GroupId = 1 },
                new ApplicationUser { Id = "user-a-c", UserName = "jordan@example.com", Email = "jordan@example.com", DisplayName = "Jordan", GroupId = 1 },
                new ApplicationUser { Id = "user-x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "Xavier", GroupId = 2 });

            var finalized = new Bill
            {
                GroupId = 1,
                PayerUserId = "user-a-a",
                StoreName = "Demo Market",
                PurchasedOn = Today,
                CreatedAt = Time.GetUtcNow(),
                Status = BillStatus.Finalized,
                HstPercent = 13m,
                ReceiptTotalCents = 100,
                FinalizedAt = Time.GetUtcNow()
            };
            finalized.Members.Add(new BillMember { UserId = "user-a-a" });
            finalized.Members.Add(new BillMember { UserId = "user-a-b" });
            var item = new BillItem { Position = 1, Name = "Milk", Quantity = 1, UnitsPerPack = 1, LineCents = 100, HasHst = false };
            item.Shares.Add(new ItemShare { UserId = "user-a-a", Units = 1, ItemCents = 100, TaxCents = 0 });
            finalized.Items.Add(item);
            context.Bills.Add(finalized);
            await context.SaveChangesAsync();
            FinalizedBillId = finalized.Id;
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
