using Microsoft.IdentityModel.JsonWebTokens;

namespace Aquila.Infrastructure.Security;

public static class AuthClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Name = JwtRegisteredClaimNames.Name;
    public const string Role = "role";
}
