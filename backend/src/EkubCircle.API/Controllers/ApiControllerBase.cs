using System.Security.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace EkubCircle.API.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected bool TryGetCurrentUserId(out int userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out userId) && userId > 0;
    }

    protected int GetCurrentUserIdOrThrow()
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            throw new AuthenticationException("Invalid or missing user token claim.");
        }
        return userId;
    }
}
