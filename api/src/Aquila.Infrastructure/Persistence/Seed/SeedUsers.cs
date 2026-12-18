using Aquila.Domain.Enums;

namespace Aquila.Infrastructure.Persistence.Seed;

public static class SeedUsers
{
    public static readonly IReadOnlyList<SeedUser> All =
    [
        new("Administrador", "admin@aquila.local", "Admin@123", UserRole.Admin, true),
        new("Operador", "operador@aquila.local", "Operador@123", UserRole.Operator, true),
        new("Gestor", "gestor@aquila.local", "Gestor@123", UserRole.Manager, true),
        new("Operador Inativo", "inativo@aquila.local", "Inativo@123", UserRole.Operator, false)
    ];
}

public record SeedUser(string Name, string Email, string Password, UserRole Role, bool Active);
