using System.Security.Claims;
using Aquila.Infrastructure.Security;

namespace Aquila.Api.Authorization;

public static class ClaimsPrincipalExtensions
{
    public static long? GetUserId(this ClaimsPrincipal user) =>
        long.TryParse(user.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;
}
