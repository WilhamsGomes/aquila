using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Customers;
using Aquila.Domain.Entities;
using Aquila.Infrastructure.Persistence;
using Aquila.Infrastructure.Persistence.Querying;
using Microsoft.EntityFrameworkCore;

namespace Aquila.Infrastructure.Repositories;

public class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    public Task<PagedResult<CustomerDto>> ListAsync(CustomerFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Customers.AsNoTracking();

        if (filter.Active is { } active)
            query = query.Where(c => c.Active == active);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = LikePattern.Contains(filter.Search.Trim());
            var digits = new string(filter.Search.Where(char.IsDigit).ToArray());
            var document = digits.Length > 0 ? LikePattern.StartsWith(digits) : null;

            query = query.Where(c =>
                EF.Functions.ILike(c.Name, text)
                || (c.Email != null && EF.Functions.ILike(c.Email, text))
                || (document != null && EF.Functions.Like(c.Document, document)));
        }

        return query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(CustomerDto.Projection)
            .ToPagedResultAsync(filter.Page, filter.PageSize, cancellationToken);
    }

    public Task<CustomerDto?> GetAsync(long id, CancellationToken cancellationToken = default) =>
        db.Customers.AsNoTracking().Where(c => c.Id == id).Select(CustomerDto.Projection).FirstOrDefaultAsync(cancellationToken);

    public Task<Customer?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> DocumentExistsAsync(string document, long? exceptId, CancellationToken cancellationToken = default) =>
        db.Customers.AnyAsync(c => c.Document == document && c.Id != exceptId, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, long? exceptId, CancellationToken cancellationToken = default) =>
        db.Customers.AnyAsync(c => c.Email == email && c.Id != exceptId, cancellationToken);

    public void Add(Customer customer) => db.Customers.Add(customer);
}
