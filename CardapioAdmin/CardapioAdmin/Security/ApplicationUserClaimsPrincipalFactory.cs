using System.Globalization;
using System.Security.Claims;
using CardapioAdmin.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CardapioAdmin.Security;

public class ApplicationUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<int>>
{
    public ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<int>> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(
            AdminClaimTypes.LojaId,
            user.LojaId.ToString(CultureInfo.InvariantCulture)));
        return identity;
    }
}
