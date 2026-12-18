using Aquila.Domain.Exceptions;

namespace Aquila.Domain.Entities;

public class Customer
{
    public long Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Document { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public bool Active { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Customer() { }

    public Customer(string name, string document, string? email, string? phone)
    {
        SetData(name, document, email, phone);
        Active = true;
        CreatedAt = UpdatedAt = DateTime.UtcNow;
    }

    public void Update(string name, string document, string? email, string? phone)
    {
        SetData(name, document, email, phone);
        Touch();
    }

    public void Activate()
    {
        Active = true;
        Touch();
    }

    public void Deactivate()
    {
        Active = false;
        Touch();
    }

    private void SetData(string name, string document, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do cliente é obrigatório.");

        var digits = new string((document ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length is not (11 or 14))
            throw new DomainException("O documento deve ser um CPF (11 dígitos) ou CNPJ (14 dígitos).");

        Name = name.Trim();
        Document = digits;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
