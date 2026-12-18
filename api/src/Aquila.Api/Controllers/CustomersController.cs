using Aquila.Api.Authorization;
using Aquila.Api.Contracts.Customers;
using Aquila.Application.Common;
using Aquila.Application.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Tags("Clientes")]
[Route("api/customers")]
[Authorize(Policy = Policies.ViewData)]
public class CustomersController(CustomerService customers) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista clientes com busca e paginação")]
    [EndpointDescription("search procura no nome e no e-mail, ou no começo do documento (aceita pontuação). Ordenado por nome.")]
    [ProducesResponseType<PagedResult<CustomerDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] CustomerQuery query, CancellationToken cancellationToken) =>
        Ok(await customers.ListAsync(
            new CustomerFilter(query.Search, query.Active, query.Page, query.PageSize),
            cancellationToken));

    [HttpGet("{id:long}")]
    [EndpointSummary("Busca um cliente pelo id")]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken) =>
        Ok(await customers.GetAsync(id, cancellationToken));

    [HttpPost]
    [EndpointSummary("Cadastra um cliente")]
    [EndpointDescription("O documento é gravado só com dígitos (CPF com 11 ou CNPJ com 14) e o e-mail em minúsculas. Documento ou e-mail já cadastrado retorna 409.")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await customers.CreateAsync(ToInput(request), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:long}")]
    [EndpointSummary("Atualiza um cliente")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, CustomerRequest request, CancellationToken cancellationToken) =>
        Ok(await customers.UpdateAsync(id, ToInput(request), cancellationToken));

    [HttpPost("{id:long}/deactivate")]
    [EndpointSummary("Inativa um cliente")]
    [EndpointDescription("Clientes não são excluídos, para preservar o histórico de pedidos. Cliente inativo não recebe novos pedidos.")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        await customers.SetActiveAsync(id, false, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/activate")]
    [EndpointSummary("Reativa um cliente")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(long id, CancellationToken cancellationToken)
    {
        await customers.SetActiveAsync(id, true, cancellationToken);
        return NoContent();
    }

    private static CustomerInput ToInput(CustomerRequest request) =>
        new(request.Name, request.Document, request.Email, request.Phone);
}
