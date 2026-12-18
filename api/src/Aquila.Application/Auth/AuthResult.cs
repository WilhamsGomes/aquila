using Aquila.Domain.Enums;

namespace Aquila.Application.Auth;

public record AuthResult(string AccessToken, DateTime ExpiresAt, AuthenticatedUser User);

public record AuthenticatedUser(long Id, string Name, string Email, UserRole Role);
