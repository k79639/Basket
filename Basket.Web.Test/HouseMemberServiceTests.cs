using Basket.Data;
using Basket.Models;
using Basket.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Basket.Web.Test;

public class HouseMemberServiceTests
{
    [Fact]
    public async Task GetMembersAsync_ReturnsCurrentHouseOnly_InNameOrder()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(1);
        var service = new HouseMemberService(context, new FakeCurrentGroup { GroupId = 1 });

        var members = await service.GetMembersAsync();

        Assert.Equal(new[] { "user-a-a", "user-a-c", "user-a-b" }, members.Select(m => m.UserId).ToArray());
        Assert.Equal(new[] { "Alex", "Jordan", "Maya" }, members.Select(m => m.Name).ToArray());
        Assert.Equal(new[] { "AL", "JO", "MA" }, members.Select(m => m.Initials).ToArray());
    }

    [Fact]
    public async Task GetMembersAsync_NullGroup_ReturnsEmpty()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(null);
        var service = new HouseMemberService(context, new FakeCurrentGroup { GroupId = null });

        var members = await service.GetMembersAsync();

        Assert.Empty(members);
    }

    [Fact]
    public async Task GetMembersAsync_DoesNotReturnOtherHouse()
    {
        await using var fixture = await TestFixture.CreateAsync();
        using var context = fixture.CreateContext(2);
        var service = new HouseMemberService(context, new FakeCurrentGroup { GroupId = 2 });

        var members = await service.GetMembersAsync();

        var member = Assert.Single(members);
        Assert.Equal("user-x", member.UserId);
        Assert.Equal("Xavier", member.Name);
    }

    private sealed class FakeCurrentGroup : ICurrentGroup
    {
        public int? GroupId { get; set; }
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private TestFixture(SqliteConnection connection) { _connection = connection; }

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
            context.Groups.AddRange(
                new Group { Id = 1, Name = "House 1", HstPercent = 13m },
                new Group { Id = 2, Name = "House 2", HstPercent = 13m });
            context.Users.AddRange(
                new ApplicationUser { Id = "user-a-b", UserName = "maya@example.com", Email = "maya@example.com", DisplayName = "Maya", GroupId = 1 },
                new ApplicationUser { Id = "user-a-a", UserName = "alex@example.com", Email = "alex@example.com", DisplayName = "Alex", GroupId = 1 },
                new ApplicationUser { Id = "user-a-c", UserName = "jordan@example.com", Email = "jordan@example.com", DisplayName = "Jordan", GroupId = 1 },
                new ApplicationUser { Id = "user-x", UserName = "x@example.com", Email = "x@example.com", DisplayName = "Xavier", GroupId = 2 });
            await context.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
    }
}
