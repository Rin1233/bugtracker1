using System.Security.Claims;

namespace BugTracker.Api.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id текущего пользователя из cookie. Использовать только в методах с [Authorize].</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
