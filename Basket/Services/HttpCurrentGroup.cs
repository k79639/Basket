using System.Security.Claims;

namespace Basket.Services;

public class HttpCurrentGroup(IHttpContextAccessor httpContextAccessor) : ICurrentGroup
{
    public const string ClaimType = "basket:group_id";

    public int? GroupId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimType);
            return int.TryParse(value, out var groupId) ? groupId : null;
        }
    }
}
