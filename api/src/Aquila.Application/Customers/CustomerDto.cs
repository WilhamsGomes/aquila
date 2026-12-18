using System.Linq.Expressions;
using Aquila.Domain.Entities;

namespace Aquila.Application.Customers;

public record CustomerDto(
    long Id,
    string Name,
    string Document,
    string? Email,
    string? Phone,
    bool Active,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static readonly Expression<Func<Customer, CustomerDto>> Projection = c =>
        new CustomerDto(c.Id, c.Name, c.Document, c.Email, c.Phone, c.Active, c.CreatedAt, c.UpdatedAt);
}
