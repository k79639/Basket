using System.Security.Claims;
using Basket.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Basket.Services;

public class BasketClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> optionsAccessor)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, optionsAccessor)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.GroupId.HasValue)
        {
            identity.AddClaim(new Claim(HttpCurrentGroup.ClaimType, user.GroupId.Value.ToString()));
        }

        return identity;
    }
}
