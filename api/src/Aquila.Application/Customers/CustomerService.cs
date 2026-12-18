using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Exceptions;
using Aquila.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Aquila.Application.Customers;

public class CustomerService(ICustomerRepository customers, IUnitOfWork unitOfWork, ILogger<CustomerService> logger)
{
    public Task<PagedResult<CustomerDto>> ListAsync(CustomerFilter filter, CancellationToken cancellationToken = default) =>
        customers.ListAsync(filter, cancellationToken);

    public async Task<CustomerDto> GetAsync(long id, CancellationToken cancellationToken = default) =>
        await customers.GetAsync(id, cancellationToken) ?? throw NotFound(id);

    public async Task<CustomerDto> CreateAsync(CustomerInput input, CancellationToken cancellationToken = default)
    {
        var customer = new Customer(input.Name, input.Document, input.Email, input.Phone);
        await EnsureUniqueAsync(customer, null, cancellationToken);

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cliente {CustomerId} cadastrado", customer.Id);

        return await GetAsync(customer.Id, cancellationToken);
    }

    public async Task<CustomerDto> UpdateAsync(long id, CustomerInput input, CancellationToken cancellationToken = default)
    {
        var customer = await customers.FindAsync(id, cancellationToken) ?? throw NotFound(id);

        customer.Update(input.Name, input.Document, input.Email, input.Phone);
        await EnsureUniqueAsync(customer, id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cliente {CustomerId} atualizado", id);

        return await GetAsync(id, cancellationToken);
    }

    public async Task SetActiveAsync(long id, bool active, CancellationToken cancellationToken = default)
    {
        var customer = await customers.FindAsync(id, cancellationToken) ?? throw NotFound(id);

        if (customer.Active == active)
            return;

        if (active)
            customer.Activate();
        else
            customer.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cliente {CustomerId} {Action}", id, active ? "reativado" : "inativado");
    }

    private async Task EnsureUniqueAsync(Customer customer, long? exceptId, CancellationToken cancellationToken)
    {
        if (await customers.DocumentExistsAsync(customer.Document, exceptId, cancellationToken))
            throw new ConflictException("Já existe um cliente com este documento.");

        if (customer.Email is not null && await customers.EmailExistsAsync(customer.Email, exceptId, cancellationToken))
            throw new ConflictException("Já existe um cliente com este e-mail.");
    }

    private static NotFoundException NotFound(long id) => new($"Cliente {id} não encontrado.");
}
