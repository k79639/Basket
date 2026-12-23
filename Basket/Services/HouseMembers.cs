using Basket.Core;
using Basket.Data;
using Microsoft.EntityFrameworkCore;

namespace Basket.Services;

public sealed record HouseMember(string UserId, string Name, string Initials);

public interface IHouseMemberService
{
    Task<IReadOnlyList<HouseMember>> GetMembersAsync();
}

public class HouseMemberService(ApplicationDbContext db, ICurrentGroup currentGroup) : IHouseMemberService
{
    public async Task<IReadOnlyList<HouseMember>> GetMembersAsync()
    {
        if (currentGroup.GroupId is null)
        {
            return Array.Empty<HouseMember>();
        }

        var members = await db.Users
            .AsNoTracking()
            .Where(u => u.GroupId == currentGroup.GroupId.Value)
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();

        return members
            .Select(u =>
            {
                var name = NameHelper.DisplayOrEmailName(u.DisplayName, u.Email);
                return new HouseMember(u.Id, name, NameHelper.Initials(name));
            })
            .OrderBy(m => m.Name, StringComparer.Ordinal)
            .ThenBy(m => m.UserId, StringComparer.Ordinal)
            .ToList();
    }
}
