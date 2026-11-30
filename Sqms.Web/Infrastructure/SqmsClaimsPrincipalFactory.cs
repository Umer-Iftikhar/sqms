using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Sqms.Core.Common;
using Sqms.Core.Models;

namespace Sqms.Web.Infrastructure;

// Identity already puts the user id and roles into the login cookie.
// We add the staff member's DepartmentId too, so building a CurrentUser
// needs no database call on every request.
public class SqmsClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public SqmsClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("FullName", user.FullName));
        if (user.DepartmentId.HasValue)
        {
            identity.AddClaim(new Claim(SqmsClaimTypes.DepartmentId, user.DepartmentId.Value.ToString()));
        }
        return identity;
    }
}
