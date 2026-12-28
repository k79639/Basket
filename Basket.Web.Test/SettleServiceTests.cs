using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class SettleServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task MayaOverview_CardsOwedToHer_OrderedByCentsWithBillCounts()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var overview = await service.GetOverviewAsync("maya");

        Assert.Equal(9108, overview.TotalOwedToYou);
        Assert.Equal(0, overview.TotalYouOwe);
        Assert.Equal(
            new[]
            {
                new SettleCard("sam", "Sam", "SA", false, 3367, 2),
                new SettleCard("alex", "Alex", "AL", false, 2975, 3),
                new SettleCard("jordan", "Jordan", "JO", false, 2766, 2)
            },
            overview.Cards);
        Assert.Empty(overview.Recent);
    }

    [Fact]
    public async Task AlexOverview_YouOweAndOwedToYou()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var overview = await service.GetOverviewAsync("alex");

        Assert.Equal(2975, overview.TotalYouOwe);
        Assert.Equal(500, overview.TotalOwedToYou);
        Assert.Equal(
            new[]
            {
                new SettleCard("maya", "Maya", "MA", true, 2975, 3),
                new SettleCard("jordan", "Jordan", "JO", false, 500, 1)
            },
            overview.Cards);
    }

    [Fact]
    public async Task JordanOverview_OwesMayaAndAlex()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var overview = await service.GetOverviewAsync("jordan");

        Assert.Equal(3266, overview.TotalYouOwe);
        Assert.Equal(0, overview.TotalOwedToYou);
        Assert.Equal(
            new[]
            {
                new SettleCard("maya", "Maya", "MA", true, 2766, 2),
                new SettleCard("alex", "Alex", "AL", true, 500, 1)
            },
            overview.Cards);
    }

    [Fact]
    public async Task EmptyOverviews_RileyNullGroupAndOtherGroupUser()
    {
        await using var fixture = await TestFixture.CreateAsync();

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var riley = await service.GetOverviewAsync("riley");
            Assert.Empty(riley.Cards);
            Assert.Equal(0, riley.TotalYouOwe);
            Assert.Equal(0, riley.TotalOwedToYou);
            Assert.Empty(riley.Recent);

            var x = await service.GetOverviewAsync("user-x");
            Assert.Empty(x.Cards);
            Assert.Equal(0, x.TotalYouOwe);
            Assert.Equal(0, x.TotalOwedToYou);
            Assert.Empty(x.Recent);
        }

        using (var context = fixture.CreateContext(null))
        {
            var service = fixture.CreateService(context, null);
            var none = await service.GetOverviewAsync("maya");
            Assert.Empty(none.Cards);
            Assert.Equal(0, none.TotalYouOwe);
            Assert.Equal(0, none.TotalOwedToYou);
            Assert.Empty(none.Recent);
        }
    }

    [Fact]
    public async Task RecordPayment_UpdatesBalancesAndShowsOnlyToParticipants()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int paymentId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var result = await service.RecordPaymentAsync("maya", "alex", 2000, "key-alex-2000");
            Assert.Equal(DraftStatus.Ok, result.Status);
            paymentId = result.Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);

            var maya = await service.GetOverviewAsync("maya");
            Assert.Contains(new SettleCard("alex", "Alex", "AL", false, 975, 3), maya.Cards);
            Assert.Equal(7108, maya.TotalOwedToYou);
            var mayaRow = Assert.Single(maya.Recent);
            Assert.Equal(paymentId, mayaRow.PaymentId);
            Assert.Equal("Alex", mayaRow.FromName);
            Assert.Equal("Maya", mayaRow.ToName);
            Assert.True(mayaRow.IReceived);
            Assert.Equal(2000, mayaRow.Cents);
            Assert.False(mayaRow.Undone);
            Assert.True(mayaRow.CanUndo);

            var alex = await service.GetOverviewAsync("alex");
            Assert.Contains(new SettleCard("maya", "Maya", "MA", true, 975, 3), alex.Cards);
            var alexRow = Assert.Single(alex.Recent);
            Assert.False(alexRow.IReceived);
            Assert.False(alexRow.CanUndo);

            var jordan = await service.GetOverviewAsync("jordan");
            Assert.Empty(jordan.Recent);
        }
    }

    [Fact]
    public async Task RecordPayment_InvalidCases()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", 2976, "key-too-much-1")).Status);
        Assert.Equal("That is more than they owe you.", (await service.RecordPaymentAsync("maya", "alex", 2976, "key-too-much-1")).Error);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", 0, "key-zero-cents")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", -5, "key-negative-5")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "maya", 100, "key-same-person")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "user-x", 100, "key-group-two")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("alex", "maya", 100, "key-maya-owes-0")).Status);
        Assert.Equal("They do not owe you anything.", (await service.RecordPaymentAsync("alex", "maya", 100, "key-maya-owes-0")).Error);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("sam", "riley", 100, "key-riley-owes-0")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", 100, "")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", 100, "key with space")).Status);
        Assert.Equal(DraftStatus.Invalid, (await service.RecordPaymentAsync("maya", "alex", 100, "short")).Status);

        using (var nullContext = fixture.CreateContext(null))
        {
            var nullService = fixture.CreateService(nullContext, null);
            Assert.Equal(DraftStatus.Invalid, (await nullService.RecordPaymentAsync("maya", "alex", 100, "key-null-group")).Status);
        }
    }

    [Fact]
    public async Task ExactPayment_RemovesCard()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var result = await service.RecordPaymentAsync("maya", "alex", 2975, "key-exact-2975");
        Assert.Equal(DraftStatus.Ok, result.Status);

        var maya = await service.GetOverviewAsync("maya");
        Assert.DoesNotContain(maya.Cards, c => c.OtherUserId == "alex");
        Assert.Equal(6133, maya.TotalOwedToYou);

        var alex = await service.GetOverviewAsync("alex");
        Assert.DoesNotContain(alex.Cards, c => c.OtherUserId == "maya");
        Assert.Equal(0, alex.TotalYouOwe);
        Assert.Equal(500, alex.TotalOwedToYou);
    }

    [Fact]
    public async Task Idempotency_SameKeyTwiceReturnsSameIdAndDifferentReceiverIsSeparate()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var first = await service.RecordPaymentAsync("maya", "alex", 100, "key-same-12345");
        var second = await service.RecordPaymentAsync("maya", "alex", 100, "key-same-12345");
        Assert.Equal(DraftStatus.Ok, first.Status);
        Assert.Equal(DraftStatus.Ok, second.Status);
        Assert.Equal(first.Value, second.Value);
        Assert.Equal(1, await context.Payments.IgnoreQueryFilters().CountAsync(p => p.IdempotencyKey == "key-same-12345"));

        var otherReceiver = await service.RecordPaymentAsync("alex", "jordan", 100, "key-same-12345");
        Assert.Equal(DraftStatus.Ok, otherReceiver.Status);
        Assert.NotEqual(first.Value, otherReceiver.Value);
        Assert.Equal(2, await context.Payments.IgnoreQueryFilters().CountAsync(p => p.IdempotencyKey == "key-same-12345"));
    }

    [Fact]
    public async Task PaymentFromJordanToAlex_RemovesTheirPairAndKeepsMayaCards()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        var mayaBefore = await service.GetOverviewAsync("maya");

        var result = await service.RecordPaymentAsync("alex", "jordan", 500, "key-jordan-alex");
        Assert.Equal(DraftStatus.Ok, result.Status);

        var alex = await service.GetOverviewAsync("alex");
        Assert.DoesNotContain(alex.Cards, c => c.OtherUserId == "jordan");
        Assert.Equal(2975, alex.TotalYouOwe);
        Assert.Equal(0, alex.TotalOwedToYou);

        var mayaAfter = await service.GetOverviewAsync("maya");
        Assert.Equal(mayaBefore.Cards, mayaAfter.Cards);
        Assert.Equal(mayaBefore.TotalOwedToYou, mayaAfter.TotalOwedToYou);
    }

    [Fact]
    public async Task UndoPayment_KeepsRowAndRestoresDebt_AndChecksReceiverWindowAndDuplicates()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int paymentId;
        using (var context = fixture.CreateContext(1))
        {
            paymentId = (await new SettleService(context, new FakeCurrentGroup { GroupId = 1 }, fixture.Time)
                .RecordPaymentAsync("maya", "alex", 2000, "key-undo-2000")).Value;
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);

            var undone = await service.UndoPaymentAsync("maya", paymentId);
            Assert.Equal(DraftStatus.Ok, undone.Status);
            Assert.True(undone.Value);

            var row = await context.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == paymentId);
            Assert.NotNull(row);
            Assert.Equal(fixture.Time.GetUtcNow(), row!.UndoneAt);

            var maya = await service.GetOverviewAsync("maya");
            Assert.Contains(new SettleCard("alex", "Alex", "AL", false, 2975, 3), maya.Cards);
            var mayaRow = Assert.Single(maya.Recent);
            Assert.True(mayaRow.Undone);
            Assert.False(mayaRow.CanUndo);

            Assert.Equal(DraftStatus.NotFound, (await service.UndoPaymentAsync("alex", paymentId)).Status);
            Assert.Equal(DraftStatus.Invalid, (await service.UndoPaymentAsync("maya", paymentId)).Status);
            Assert.Equal("This payment was already undone.", (await service.UndoPaymentAsync("maya", paymentId)).Error);
        }

        using (var context = fixture.CreateContext(2))
        {
            var service = fixture.CreateService(context, 2);
            Assert.Equal(DraftStatus.NotFound, (await service.UndoPaymentAsync("user-x", paymentId)).Status);
        }

        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            var lateId = (await service.RecordPaymentAsync("maya", "alex", 100, "key-late-undo")).Value;
            fixture.Time.SetUtcNow(Now.AddHours(25));
            Assert.Equal(DraftStatus.Invalid, (await service.UndoPaymentAsync("maya", lateId)).Status);
            Assert.Equal("You can only undo a payment for 24 hours.", (await service.UndoPaymentAsync("maya", lateId)).Error);
        }
    }

    [Fact]
    public async Task Undo_At23HoursWorks_After24HoursFails()
    {
        await using var fixture = await TestFixture.CreateAsync();
        int paymentId;
        using (var context = fixture.CreateContext(1))
        {
            var service = fixture.CreateService(context, 1);
            paymentId = (await service.RecordPaymentAsync("maya", "alex", 100, "key-undo-window")).Value;
            fixture.Time.SetUtcNow(Now.AddHours(23));
            var row = await service.GetOverviewAsync("maya");
            Assert.True(Assert.Single(row.Recent).CanUndo);
            Assert.Equal(DraftStatus.Ok, (await service.UndoPaymentAsync("maya", paymentId)).Status);
        }
    }

    [Fact]
    public async Task CanUndo_FalseForPayerAndAfter24Hours()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = fixture.CreateService(context, 1);

        await service.RecordPaymentAsync("maya", "alex", 100, "key-can-undo-check");
        Assert.True(Assert.Single((await service.GetOverviewAsync("maya")).Recent).CanUndo);
        Assert.False(Assert.Single((await service.GetOverviewAsync("alex")).Recent).CanUndo);

        fixture.Time.SetUtcNow(Now.AddHours(24));
        Assert.False(Assert.Single((await service.GetOverviewAsync("maya")).Recent).CanUndo);
    }

    [Fact]
    public async Task Recent_LimitedTo20NewestFirst()
    {
        await using var fixture = await TestFixture.CreateAsync();
        for (var i = 0; i < 25; i++)
        {
            fixture.Time.SetUtcNow(Now.AddMinutes(i));
            using var context = fixture.CreateContext(1);
            var service = fixture.CreateService(context, 1);
            var result = await service.RecordPaymentAsync("alex", "jordan", 1, $"key-recent-{i:D2}");
            Assert.Equal(DraftStatus.Ok, result.Status);
        }

        using var checkContext = fixture.CreateContext(1);
        var checkService = fixture.CreateService(checkContext, 1);
        var recent = (await checkService.GetOverviewAsync("alex")).Recent;

        Assert.Equal(20, recent.Count);
        Assert.Equal(Enumerable.Range(5, 20).Reverse(),
            recent.Select(r => (int)(r.CreatedAt - Now).TotalMinutes));
        for (var i = 1; i < recent.Count; i++)
        {
            Assert.True(recent[i - 1].CreatedAt >= recent[i].CreatedAt);
        }
    }

    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = Now;
        public void SetUtcNow(DateTimeOffset value) => _utcNow = value;
        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public TestTimeProvider Time { get; } = new();

        private TestFixture(SqliteConnection connection)
        {
            _connection = connection;
        }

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

        public SettleService CreateService(ApplicationDbContext context, int? groupId)
            => new(context, new FakeCurrentGroup { GroupId = groupId }, Time);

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
                new ApplicationUser { Id = "sam", UserName = "sam@example.com", Email = "sam@example.com", DisplayName = "Sam", GroupId = 1 },
                new ApplicationUser { Id = "riley", UserName = "riley@example.com", Email = "riley@example.com", DisplayName = "Riley", GroupId = 1 },
                new ApplicationUser { Id = "user-x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "X", GroupId = 2 },
                new ApplicationUser { Id = "user-y", UserName = "y@example.com", Email = "y@example.com", DisplayName = "Y", GroupId = 2 });

            AddBill(context, 1, 1, "maya", BillStatus.Finalized, Now.AddDays(-200),
                ("maya", 1438), ("alex", 1690), ("jordan", 871), ("sam", 869));
            AddBill(context, 2, 1, "maya", BillStatus.Finalized, Now.AddDays(-10),
                ("maya", 1610), ("alex", 2285), ("jordan", 1895), ("sam", 2498));
            AddBill(context, 3, 1, "alex", BillStatus.Finalized, Now.AddDays(-5),
                ("alex", 300), ("maya", 1000), ("jordan", 500));
            AddBill(context, 4, 1, "maya", BillStatus.Draft, Now,
                ("alex", 9999));
            AddBill(context, 5, 2, "user-x", BillStatus.Finalized, Now.AddDays(-3),
                ("user-x", 500), ("user-y", 700));

            await context.SaveChangesAsync();
        }

        private static void AddBill(
            ApplicationDbContext context,
            int billId,
            int groupId,
            string payerId,
            BillStatus status,
            DateTimeOffset createdAt,
            params (string UserId, int Cents)[] shares)
        {
            var bill = new Bill
            {
                Id = billId,
                GroupId = groupId,
                PayerUserId = payerId,
                StoreName = "Market",
                PurchasedOn = DateOnly.FromDateTime(createdAt.UtcDateTime),
                CreatedAt = createdAt,
                Status = status,
                HstPercent = 13m,
                FinalizedAt = status == BillStatus.Finalized ? createdAt : null
            };

            foreach (var (userId, cents) in shares)
            {
                bill.Members.Add(new BillMember { UserId = userId });
            }

            var item = new BillItem
            {
                Id = billId,
                BillId = billId,
                Position = 1,
                Name = "Groceries",
                Quantity = 1,
                UnitsPerPack = 1,
                LineCents = shares.Sum(s => s.Cents),
                HasHst = false
            };
            foreach (var (userId, cents) in shares)
            {
                item.Shares.Add(new ItemShare { UserId = userId, Units = 1, ItemCents = cents, TaxCents = 0 });
            }

            bill.Items.Add(item);
            context.Bills.Add(bill);
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
