using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class BillServiceTests
{
    [Fact]
    public async Task GetMemberBillsAsync_ForB_ReturnsOnlyRecentFinalizedBill()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var result = await service.GetMemberBillsAsync("user-a-b", fixture.Today.AddDays(-90));

        var bill = Assert.Single(result);
        Assert.Equal(10, bill.BillId);
        Assert.Equal("Metro Market", bill.StoreName);
        Assert.Equal(fixture.Today, bill.PurchasedOn);
        Assert.Equal("A Payer", bill.PayerName);
        Assert.False(bill.PaidByMe);
        Assert.Equal(1052, bill.TotalCents);
        Assert.Equal(752, bill.MyShareCents);
    }

    [Fact]
    public async Task GetMemberBillsAsync_ForA_ReturnsRecentBillAsPayer()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var result = await service.GetMemberBillsAsync("user-a-a", fixture.Today.AddDays(-90));

        var bill = Assert.Single(result);
        Assert.Equal(10, bill.BillId);
        Assert.True(bill.PaidByMe);
        Assert.Equal(300, bill.MyShareCents);
    }

    [Fact]
    public async Task NonMember_GetsEmptyListAndNullDetail()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var list = await service.GetMemberBillsAsync("user-a-c", fixture.Today.AddDays(-200));
        var detail = await service.GetMemberBillAsync(10, "user-a-c");

        Assert.Empty(list);
        Assert.Null(detail);
    }

    [Fact]
    public async Task DraftBillDetail_IsNull()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var detail = await service.GetMemberBillAsync(11, "user-a-b");

        Assert.Null(detail);
    }

    [Fact]
    public async Task OldBill_FilteredBySince()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var recentOnly = await service.GetMemberBillsAsync("user-a-b", fixture.Today.AddDays(-90));
        var withOld = await service.GetMemberBillsAsync("user-a-b", fixture.Today.AddDays(-200));

        Assert.DoesNotContain(recentOnly, b => b.BillId == 12);
        Assert.Contains(withOld, b => b.BillId == 12);
    }

    [Fact]
    public async Task GetMemberBillAsync_ForB_ReturnsExpectedDetail()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var detail = await service.GetMemberBillAsync(10, "user-a-b");

        Assert.NotNull(detail);
        Assert.Equal(10, detail.BillId);
        Assert.Equal("Metro Market", detail.StoreName);
        Assert.Equal(fixture.Today, detail.PurchasedOn);
        Assert.Equal("A Payer", detail.PayerName);
        Assert.False(detail.PaidByMe);
        Assert.Equal(1052, detail.ReceiptTotalCents);
        Assert.Equal(2, detail.MemberCount);

        Assert.Single(detail.Result.Split);
        Assert.Single(detail.Result.OnlyYours);
        Assert.Equal(400, detail.Result.OnlyYoursItemCents);
        Assert.Equal(52, detail.Result.OnlyYoursTaxCents);
        Assert.Equal(300, detail.Result.SplitItemCents);
        Assert.Equal(0, detail.Result.SplitTaxCents);
        Assert.Equal(700, detail.Result.ItemCents);
        Assert.Equal(52, detail.Result.TaxCents);
        Assert.Equal(752, detail.Result.TotalCents);

        Assert.Equal(2, detail.Names.Count);
        Assert.Equal("A Payer", detail.Names["user-a-a"]);
        Assert.Equal("B Member", detail.Names["user-a-b"]);
    }

    [Fact]
    public async Task Group2Bill_IsHiddenFromGroup1Context()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new BillService(context);

        var detail = await service.GetMemberBillAsync(20, "user-x");

        Assert.Null(detail);
    }

    [Fact]
    public async Task NullGroup_ReturnsEmptyAndNull()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(null);
        var service = new BillService(context);

        var list = await service.GetMemberBillsAsync("user-a-b", DateOnly.MinValue);
        var detail = await service.GetMemberBillAsync(10, "user-a-b");

        Assert.Empty(list);
        Assert.Null(detail);
    }

    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.UtcNow);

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
            context.Groups.AddRange(group1, group2);

            context.Users.AddRange(
                new ApplicationUser { Id = "user-a-a", UserName = "a@example.com", Email = "a@example.com", DisplayName = "A Payer", GroupId = 1 },
                new ApplicationUser { Id = "user-a-b", UserName = "b@example.com", Email = "b@example.com", DisplayName = "B Member", GroupId = 1 },
                new ApplicationUser { Id = "user-a-c", UserName = "c@example.com", Email = "c@example.com", DisplayName = "C Outsider", GroupId = 1 },
                new ApplicationUser { Id = "user-x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "X Other", GroupId = 2 });

            var recent = new Bill
            {
                Id = 10,
                GroupId = 1,
                PayerUserId = "user-a-a",
                StoreName = "Metro Market",
                PurchasedOn = Today,
                CreatedAt = DateTimeOffset.UtcNow,
                Status = BillStatus.Finalized,
                HstPercent = 13m,
                ReceiptSubtotalCents = 1000,
                ReceiptTaxCents = 52,
                ReceiptTotalCents = 1052,
                FinalizedAt = DateTimeOffset.UtcNow
            };
            recent.Members.Add(new BillMember { BillId = 10, UserId = "user-a-a" });
            recent.Members.Add(new BillMember { BillId = 10, UserId = "user-a-b" });

            var sharedItem = new BillItem { Id = 100, BillId = 10, Position = 1, Name = "Milk", RawName = "MILK", Quantity = 1, UnitsPerPack = 1, LineCents = 600, HasHst = false };
            sharedItem.Shares.Add(new ItemShare { BillItemId = 100, UserId = "user-a-a", Units = 1, ItemCents = 300, TaxCents = 0 });
            sharedItem.Shares.Add(new ItemShare { BillItemId = 100, UserId = "user-a-b", Units = 1, ItemCents = 300, TaxCents = 0 });

            var onlyBItem = new BillItem { Id = 101, BillId = 10, Position = 2, Name = "Chips", RawName = "CHIPS", Quantity = 1, UnitsPerPack = 1, LineCents = 400, HasHst = true };
            onlyBItem.Shares.Add(new ItemShare { BillItemId = 101, UserId = "user-a-b", Units = 1, ItemCents = 400, TaxCents = 52 });

            recent.Items.Add(sharedItem);
            recent.Items.Add(onlyBItem);

            var draft = new Bill
            {
                Id = 11,
                GroupId = 1,
                PayerUserId = "user-a-a",
                StoreName = "Draft Store",
                PurchasedOn = Today,
                CreatedAt = DateTimeOffset.UtcNow,
                Status = BillStatus.Draft,
                HstPercent = 13m
            };
            draft.Members.Add(new BillMember { BillId = 11, UserId = "user-a-b" });

            var old = new Bill
            {
                Id = 12,
                GroupId = 1,
                PayerUserId = "user-a-a",
                StoreName = "Old Store",
                PurchasedOn = Today.AddDays(-120),
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-120),
                Status = BillStatus.Finalized,
                HstPercent = 13m,
                ReceiptSubtotalCents = 100,
                ReceiptTaxCents = 0,
                ReceiptTotalCents = 100,
                FinalizedAt = DateTimeOffset.UtcNow.AddDays(-120)
            };
            old.Members.Add(new BillMember { BillId = 12, UserId = "user-a-b" });
            var oldItem = new BillItem { Id = 120, BillId = 12, Position = 1, Name = "Old Item", Quantity = 1, UnitsPerPack = 1, LineCents = 100, HasHst = false };
            oldItem.Shares.Add(new ItemShare { BillItemId = 120, UserId = "user-a-b", Units = 1, ItemCents = 100, TaxCents = 0 });
            old.Items.Add(oldItem);

            var otherHouse = new Bill
            {
                Id = 20,
                GroupId = 2,
                PayerUserId = "user-x",
                StoreName = "Other House Store",
                PurchasedOn = Today,
                CreatedAt = DateTimeOffset.UtcNow,
                Status = BillStatus.Finalized,
                HstPercent = 13m,
                ReceiptSubtotalCents = 200,
                ReceiptTaxCents = 0,
                ReceiptTotalCents = 200,
                FinalizedAt = DateTimeOffset.UtcNow
            };
            otherHouse.Members.Add(new BillMember { BillId = 20, UserId = "user-x" });
            var otherItem = new BillItem { Id = 200, BillId = 20, Position = 1, Name = "Other Item", Quantity = 1, UnitsPerPack = 1, LineCents = 200, HasHst = false };
            otherItem.Shares.Add(new ItemShare { BillItemId = 200, UserId = "user-x", Units = 1, ItemCents = 200, TaxCents = 0 });
            otherHouse.Items.Add(otherItem);

            context.Bills.AddRange(recent, draft, old, otherHouse);
            await context.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
