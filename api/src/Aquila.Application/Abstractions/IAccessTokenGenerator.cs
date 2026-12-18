using Aquila.Domain.Entities;

namespace Aquila.Application.Abstractions;

public interface IAccessTokenGenerator
{
    AccessToken Generate(User user);
}

public record AccessToken(string Token, DateTime ExpiresAt);
