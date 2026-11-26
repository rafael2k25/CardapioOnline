using System.Globalization;
using System.Security.Claims;

namespace CardapioAdmin.Security;

public interface ICurrentLoja
{
    int? LojaId { get; }

    int RequireLojaId();
}

public class CurrentLoja : ICurrentLoja
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentLoja(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? LojaId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User
                .FindFirstValue(AdminClaimTypes.LojaId);

            return int.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var lojaId) && lojaId > 0
                    ? lojaId
                    : null;
        }
    }

    public int RequireLojaId()
    {
        return LojaId
            ?? throw new UnauthorizedAccessException("The authenticated user has no valid store assignment.");
    }
}
