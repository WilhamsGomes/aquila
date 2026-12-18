using Aquila.Application.Common;
using Aquila.Application.Customers;
using Aquila.Domain.Entities;

namespace Aquila.Application.Abstractions;

public interface ICustomerRepository
{
    Task<PagedResult<CustomerDto>> ListAsync(CustomerFilter filter, CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetAsync(long id, CancellationToken cancellationToken = default);
    Task<Customer?> FindAsync(long id, CancellationToken cancellationToken = default);
    Task<bool> DocumentExistsAsync(string document, long? exceptId, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, long? exceptId, CancellationToken cancellationToken = default);
    void Add(Customer customer);
}
