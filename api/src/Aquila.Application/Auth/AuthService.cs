using Aquila.Application.Abstractions;

namespace Aquila.Application.Auth;

public class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator tokenGenerator)
{
    private const string TimingEqualizerHash = "$2a$11$Kx8Q0x3m3QUsYV1nN0bY4uOQe3l1bJkqk3l3m5xG2uYQp1Q3s6xQe";

    public async Task<AuthResult?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByEmailAsync(email.Trim().ToLowerInvariant(), cancellationToken);

        if (user is null)
        {
            passwordHasher.Verify(password, TimingEqualizerHash);
            return null;
        }

        if (!passwordHasher.Verify(password, user.PasswordHash) || !user.Active)
            return null;

        var token = tokenGenerator.Generate(user);
        return new AuthResult(
            token.Token,
            token.ExpiresAt,
            new AuthenticatedUser(user.Id, user.Name, user.Email, user.Role));
    }

    public async Task<AuthenticatedUser?> GetCurrentUserAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);
        return user is { Active: true }
            ? new AuthenticatedUser(user.Id, user.Name, user.Email, user.Role)
            : null;
    }
}
