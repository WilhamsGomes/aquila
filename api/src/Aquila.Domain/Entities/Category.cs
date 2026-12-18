using Aquila.Domain.Exceptions;

namespace Aquila.Domain.Entities;

public class Category
{
    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public bool Active { get; private set; }

    private Category() { }

    public Category(string name)
    {
        Rename(name);
        Active = true;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da categoria é obrigatório.");

        Name = name.Trim();
    }

    public void Activate() => Active = true;

    public void Deactivate() => Active = false;
}
