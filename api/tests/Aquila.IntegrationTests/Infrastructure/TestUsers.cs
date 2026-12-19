namespace Aquila.IntegrationTests.Infrastructure;

public enum TestUser
{
    Admin,
    Operator,
    Manager,
    InactiveOperator
}

public static class TestUsers
{
    public static (string Email, string Password) Credentials(TestUser user) => user switch
    {
        TestUser.Admin => ("admin@aquila.local", "Admin@123"),
        TestUser.Operator => ("operador@aquila.local", "Operador@123"),
        TestUser.Manager => ("gestor@aquila.local", "Gestor@123"),
        TestUser.InactiveOperator => ("inativo@aquila.local", "Inativo@123"),
        _ => throw new ArgumentOutOfRangeException(nameof(user))
    };
}
