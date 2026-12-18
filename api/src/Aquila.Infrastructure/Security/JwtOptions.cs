using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Aquila.Infrastructure.Security;

public class JwtOptions
{
    private const int MinimumSecretBytes = 32;

    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required int ExpirationMinutes { get; init; }
    public required SymmetricSecurityKey SigningKey { get; init; }
    public required bool UsesEphemeralKey { get; init; }

    public static JwtOptions FromConfiguration(IConfiguration configuration, bool requireConfiguredSecret)
    {
        var secret = configuration["Jwt:Secret"];
        var usesEphemeralKey = string.IsNullOrWhiteSpace(secret);

        if (usesEphemeralKey && requireConfiguredSecret)
            throw new InvalidOperationException("Jwt:Secret precisa ser configurado neste ambiente.");

        var keyBytes = usesEphemeralKey
            ? RandomNumberGenerator.GetBytes(64)
            : Encoding.UTF8.GetBytes(secret!);

        if (keyBytes.Length < MinimumSecretBytes)
            throw new InvalidOperationException($"Jwt:Secret precisa ter pelo menos {MinimumSecretBytes} bytes.");

        return new JwtOptions
        {
            Issuer = configuration["Jwt:Issuer"] ?? "aquila-api",
            Audience = configuration["Jwt:Audience"] ?? "aquila-web",
            ExpirationMinutes = int.TryParse(configuration["Jwt:ExpirationMinutes"], out var minutes) && minutes > 0 ? minutes : 60,
            SigningKey = new SymmetricSecurityKey(keyBytes),
            UsesEphemeralKey = usesEphemeralKey
        };
    }
}
