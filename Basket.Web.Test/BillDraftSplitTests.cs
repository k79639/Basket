using Basket.Core;
using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class BillDraftSplitTests
{
    [Fact]
    public async Task SetEvenSplit_SplitsAndValidates()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c" })).Value;
        var itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Chips", null, 1, 1, 101, false))).Value;

        var ok = await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-b", "user-a-a" });
        Assert.Equal(DraftStatus.Ok, ok.Status);

        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        var item = Assert.Single(draft.Items);
        Assert.Equal(new[] { 1, 1, 0 }, item.Units);
        Assert.Equal(101, item.LineCents);
        Assert.Equal(101, draft.Calc.PersonTotals[0].ItemCents + draft.Calc.PersonTotals[1].ItemCents);
        Assert.Equal(51, draft.Calc.PersonTotals[0].ItemCents);
        Assert.Equal(50, draft.Calc.PersonTotals[1].ItemCents);

        Assert.Equal(DraftStatus.Invalid, (await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-x" })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-b", "user-a-b" })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetEvenSplitAsync("user-a-b", draftId, itemId, Array.Empty<string>())).Status);
    }

    [Fact]
    public async Task SetUnitSplit_ValidatesTotalsAndMembership()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c", "user-a-d" })).Value;
        var itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Water", null, 1, 6, 749, true))).Value;

        var ok = await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-a-b"] = 4, ["user-a-a"] = 2 });
        Assert.Equal(DraftStatus.Ok, ok.Status);
        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        Assert.Equal(new[] { 4, 2, 0, 0 }, Assert.Single(draft.Items).Units);

        Assert.Equal(DraftStatus.Invalid, (await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-a-b"] = 3, ["user-a-a"] = 2 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-a-b"] = 5, ["user-a-a"] = 2 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-a-b"] = -1, ["user-a-a"] = 7 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-a-b"] = 0, ["user-a-a"] = 0 })).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetUnitSplitAsync("user-a-b", draftId, itemId, new Dictionary<string, int> { ["user-x"] = 6 })).Status);
    }

    [Fact]
    public async Task SplitChanges_ReplaceAndClear()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c" })).Value;
        var itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 300, false))).Value;

        await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-b", "user-a-a", "user-a-c" });
        await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-a" });

        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        var item = Assert.Single(draft.Items);
        Assert.Equal(new[] { 0, 1, 0 }, item.Units);
        Assert.Single(await context.ItemShares.Where(s => s.BillItemId == itemId).ToListAsync());

        var cleared = await service.ClearSplitAsync("user-a-b", draftId, itemId);
        Assert.Equal(DraftStatus.Ok, cleared.Status);
        draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        Assert.False(Assert.Single(draft.Items).IsSplit);
        Assert.Empty(await context.ItemShares.Where(s => s.BillItemId == itemId).ToListAsync());
    }

    [Fact]
    public async Task SplitRemainingEvenly_OnlyUnsplitItems()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c" })).Value;
        var item1 = (await service.AddItemAsync("user-a-b", draftId, new NewItem("A", null, 1, 1, 100, false))).Value;
        var item2 = (await service.AddItemAsync("user-a-b", draftId, new NewItem("B", null, 1, 1, 100, false))).Value;
        var item3 = (await service.AddItemAsync("user-a-b", draftId, new NewItem("C", null, 1, 1, 100, false))).Value;
        await service.SetEvenSplitAsync("user-a-b", draftId, item2, new[] { "user-a-a" });

        var result = await service.SplitRemainingEvenlyAsync("user-a-b", draftId);
        Assert.Equal(DraftStatus.Ok, result.Status);
        Assert.Equal(2, result.Value);

        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        Assert.Equal(new[] { 1, 1, 1 }, draft.Items.Single(i => i.ItemId == item1).Units);
        Assert.Equal(new[] { 0, 1, 0 }, draft.Items.Single(i => i.ItemId == item2).Units);
        Assert.Equal(new[] { 1, 1, 1 }, draft.Items.Single(i => i.ItemId == item3).Units);
    }

    [Fact]
    public async Task SetReceiptNumbers_UsesReceiptTax()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a" })).Value;
        await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 1000, true));
        await service.SplitRemainingEvenlyAsync("user-a-b", draftId);

        Assert.Equal(DraftStatus.Invalid, (await service.SetReceiptNumbersAsync("user-a-b", draftId, -1, null, null)).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.SetReceiptNumbersAsync("user-a-b", draftId, null, 100_000_000, null)).Status);

        var ok = await service.SetReceiptNumbersAsync("user-a-b", draftId, 1000, 200, 1200);
        Assert.Equal(DraftStatus.Ok, ok.Status);

        var draft = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
        Assert.Equal(200, draft.Calc.TaxCents);
        Assert.Equal(200, draft.Items.Sum(i => i.TaxCents));
        Assert.Equal(1200, draft.Calc.GrandTotalCents);
    }

    [Fact]
    public async Task Finalize_ValidatesAndLocks()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b", "user-a-a" })).Value;

        Assert.Equal("Add at least one item before finishing.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        var itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 1000, true))).Value;
        Assert.Equal("Split every item before finishing.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-b", "user-a-a" });
        Assert.Equal("Type the receipt subtotal, tax and total first.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        await service.SetReceiptNumbersAsync("user-a-b", draftId, null, 130, 1130);
        Assert.Equal("Type the receipt subtotal, tax and total first.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        await service.SetReceiptNumbersAsync("user-a-b", draftId, 1000, null, 1130);
        Assert.Equal("Type the receipt subtotal, tax and total first.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        await service.SetReceiptNumbersAsync("user-a-b", draftId, 1000, 130, null);
        Assert.Equal("Type the receipt subtotal, tax and total first.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        await service.SetReceiptNumbersAsync("user-a-b", draftId, 1000, 999, 1999);
        Assert.Equal("The bill does not match the receipt.", (await service.FinalizeAsync("user-a-b", draftId, false)).Error);

        var mismatchOk = await service.FinalizeAsync("user-a-b", draftId, true);
        Assert.Equal(DraftStatus.Ok, mismatchOk.Status);
        Assert.Equal(1000, mismatchOk.Value!.ReceiptSubtotalCents);
        Assert.Equal(999, mismatchOk.Value.ReceiptTaxCents);

        Assert.Equal(DraftStatus.Locked, (await service.AddItemAsync("user-a-b", draftId, new NewItem("X", null, 1, 1, 100, false))).Status);
        Assert.Equal(DraftStatus.Locked, (await service.SetReceiptNumbersAsync("user-a-b", draftId, 1, 1, 2)).Status);
        Assert.Equal(DraftStatus.Locked, (await service.FinalizeAsync("user-a-b", draftId, true)).Status);
    }

    [Fact]
    public async Task Finalize_FailsForSingleMember()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);
        var draftId = (await service.CreateDraftAsync("user-a-b", "Store", fixture.Today, new[] { "user-a-b" })).Value;
        var itemId = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Milk", null, 1, 1, 1000, false))).Value;
        await service.SetEvenSplitAsync("user-a-b", draftId, itemId, new[] { "user-a-b" });
        await service.SetReceiptNumbersAsync("user-a-b", draftId, 1000, 0, 1000);

        var result = await service.FinalizeAsync("user-a-b", draftId, false);
        Assert.Equal(DraftStatus.Invalid, result.Status);
        Assert.Equal("A bill needs at least 2 people.", result.Error);
    }

    [Fact]
    public async Task NewMethods_OtherUserOrHouse_NotFound()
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
            var service = fixture.CreateService(context, 1);
            Assert.Equal(DraftStatus.NotFound, (await service.SetEvenSplitAsync("user-a-a", draftId, itemId, new[] { "user-a-a" })).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SetUnitSplitAsync("user-a-a", draftId, itemId, new Dictionary<string, int> { ["user-a-a"] = 1 })).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.ClearSplitAsync("user-a-a", draftId, itemId)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SplitRemainingEvenlyAsync("user-a-a", draftId)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SetReceiptNumbersAsync("user-a-a", draftId, 1, 1, 1)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.FinalizeAsync("user-a-a", draftId, false)).Status);
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            Assert.Equal(DraftStatus.NotFound, (await service.SetEvenSplitAsync("user-x", draftId, itemId, new[] { "user-x" })).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SetUnitSplitAsync("user-x", draftId, itemId, new Dictionary<string, int> { ["user-x"] = 1 })).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.ClearSplitAsync("user-x", draftId, itemId)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SplitRemainingEvenlyAsync("user-x", draftId)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.SetReceiptNumbersAsync("user-x", draftId, 1, 1, 1)).Status);
            Assert.Equal(DraftStatus.NotFound, (await service.FinalizeAsync("user-x", draftId, false)).Status);
        }
    }

    [Fact]
    public async Task EndToEnd_DemoFinalize_VisibleToMembersOnly()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int draftId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            draftId = (await service.CreateDraftAsync("user-a-b", "Metro", fixture.Today, new[] { "user-a-b", "user-a-a", "user-a-c", "user-a-d" })).Value;

            var oat = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Oat Milk 2L", null, 1, 1, 549, false))).Value;
            var bread = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Sourdough Loaf", null, 1, 1, 599, false))).Value;
            var pods = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Dishwasher Pods 32ct", null, 1, 1, 1699, true))).Value;
            var chips = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Kettle Chips Sea Salt", null, 1, 1, 475, true))).Value;
            var water = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Sparkling Water 6-pack", null, 1, 6, 749, true))).Value;
            var greens = (await service.AddItemAsync("user-a-b", draftId, new NewItem("Fresh Greens", null, 1, 1, 417, false))).Value;

            Assert.Equal(DraftStatus.Ok, (await service.SetEvenSplitAsync("user-a-b", draftId, chips, new[] { "user-a-a" })).Status);
            Assert.Equal(DraftStatus.Ok, (await service.SetUnitSplitAsync("user-a-b", draftId, water, new Dictionary<string, int> { ["user-a-b"] = 4, ["user-a-a"] = 2 })).Status);

            var remaining = await service.SplitRemainingEvenlyAsync("user-a-b", draftId);
            Assert.Equal(4, remaining.Value);

            var receipt = await service.SetReceiptNumbersAsync("user-a-b", draftId, 4488, 380, 4868);
            Assert.Equal(DraftStatus.Ok, receipt.Status);

            var beforeFinalize = (await service.GetDraftAsync("user-a-b", draftId)).Value!;
            Assert.Equal(ReceiptCheckStatus.Matches, beforeFinalize.Check.Status);

            var finalized = await service.FinalizeAsync("user-a-b", draftId, false);
            Assert.Equal(DraftStatus.Ok, finalized.Status);
            Assert.NotNull(finalized.Value);
            Assert.Equal(4868, finalized.Value.ReceiptTotalCents);

            // sanity: touched ids used
            Assert.True(oat > 0 && bread > 0 && pods > 0 && chips > 0 && water > 0 && greens > 0);
        }

        using (var context = fixture.CreateContext(1))
        {
            var bills = new BillService(context);
            var maya = await bills.GetMemberBillAsync(draftId, "user-a-b");
            var alex = await bills.GetMemberBillAsync(draftId, "user-a-a");
            var jordan = await bills.GetMemberBillAsync(draftId, "user-a-c");
            var sam = await bills.GetMemberBillAsync(draftId, "user-a-d");

            Assert.NotNull(maya);
            Assert.NotNull(alex);
            Assert.NotNull(jordan);
            Assert.NotNull(sam);

            Assert.Equal(1438, maya.Result.TotalCents);
            Assert.Equal(1690, alex.Result.TotalCents);
            Assert.Equal(871, jordan.Result.TotalCents);
            Assert.Equal(869, sam.Result.TotalCents);
            Assert.Equal(4868, alex.ReceiptTotalCents);

            var since = fixture.Today.AddDays(-30);
            Assert.Single(await bills.GetMemberBillsAsync("user-a-b", since));
            Assert.Single(await bills.GetMemberBillsAsync("user-a-a", since));
            Assert.Single(await bills.GetMemberBillsAsync("user-a-c", since));
            Assert.Single(await bills.GetMemberBillsAsync("user-a-d", since));
            Assert.Empty(await bills.GetMemberBillsAsync("user-a-e", since));
        }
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

        private TestFixture(SqliteConnection connection) { _connection = connection; }

        public static async Task<TestFixture> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();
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
                new ApplicationUser { Id = "user-a-d", UserName = "sam@example.com", Email = "sam@example.com", DisplayName = "Sam", GroupId = 1 },
                new ApplicationUser { Id = "user-a-e", UserName = "outsider@example.com", Email = "outsider@example.com", DisplayName = "Taylor", GroupId = 1 },
                new ApplicationUser { Id = "user-x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "Xavier", GroupId = 2 });
            await context.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
    }
}
