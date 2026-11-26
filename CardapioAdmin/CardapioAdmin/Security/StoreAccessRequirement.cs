using Microsoft.AspNetCore.Authorization;

namespace CardapioAdmin.Security;

public class StoreAccessRequirement : IAuthorizationRequirement
{
}

public class StoreAccessHandler : AuthorizationHandler<StoreAccessRequirement, int>
{
    private readonly ICurrentLoja _currentLoja;

    public StoreAccessHandler(ICurrentLoja currentLoja)
    {
        _currentLoja = currentLoja;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        StoreAccessRequirement requirement,
        int resource)
    {
        if (context.User.IsInRole(AdminRoles.SystemAdministrator)
            || (context.User.IsInRole(AdminRoles.StoreAdministrator)
                && _currentLoja.LojaId == resource))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
