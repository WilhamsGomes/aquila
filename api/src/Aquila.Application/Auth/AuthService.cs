using Aquila.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Aquila.Application.Auth;

public class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator tokenGenerator,
    ILogger<AuthService> logger)
{
    private const string TimingEqualizerHash = "$2a$11$Kx8Q0x3m3QUsYV1nN0bY4uOQe3l1bJkqk3l3m5xG2uYQp1Q3s6xQe";

    public async Task<AuthResult?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null)
        {
            passwordHasher.Verify(password, TimingEqualizerHash);
            logger.LogWarning("Login recusado para {Email}: {Reason}", MaskEmail(normalizedEmail), "usuário inexistente");
            return null;
        }

        var passwordMatches = passwordHasher.Verify(password, user.PasswordHash);
        if (!passwordMatches || !user.Active)
        {
            logger.LogWarning(
                "Login recusado para {Email} (usuário {UserId}): {Reason}",
                MaskEmail(normalizedEmail),
                user.Id,
                passwordMatches ? "usuário inativo" : "senha incorreta");
            return null;
        }

        logger.LogInformation("Login realizado: usuário {UserId} ({Role})", user.Id, user.Role);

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

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
