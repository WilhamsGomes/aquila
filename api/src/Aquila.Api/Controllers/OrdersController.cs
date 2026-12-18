using Aquila.Api.Authorization;
using Aquila.Api.Contracts.Orders;
using Aquila.Application.Common;
using Aquila.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Tags("Pedidos")]
[Route("api/orders")]
[Authorize(Policy = Policies.ViewData)]
public class OrdersController(OrderService orders) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista pedidos com filtros, ordenação e paginação")]
    [EndpointDescription("from e to são datas inclusivas no fuso America/Sao_Paulo. Ordenação padrão: data decrescente.")]
    [ProducesResponseType<PagedResult<OrderSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        Ok(await orders.ListAsync(
            new OrderFilter(
                query.From,
                query.To,
                query.Status,
                query.CustomerId,
                query.SortBy,
                query.SortDirection,
                query.Page,
                query.PageSize),
            cancellationToken));

    [HttpGet("{id:long}")]
    [EndpointSummary("Busca um pedido com os itens")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken) =>
        Ok(await orders.GetAsync(id, cancellationToken));

    [HttpPost]
    [EndpointSummary("Cria um pedido pendente")]
    [EndpointDescription("O pedido nasce Pending, com totais de prévia; o estoque não muda. Produto repetido na lista é somado num item só. Cliente ou produto inativo ou inexistente retorna 422.")]
    [Authorize(Policy = Policies.OperateOrders)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var order = await orders.CreateAsync(
            new CreateOrderInput(
                request.CustomerId,
                request.Items.Select(i => new CreateOrderItemInput(i.ProductId, i.Quantity)).ToList()),
            userId,
            cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpPost("{id:long}/confirm")]
    [EndpointSummary("Confirma um pedido")]
    [EndpointDescription("Executa a procedure sp_confirm_order: registra o preço vigente, baixa o estoque e calcula desconto e total oficiais. Erros: AQ001 (404), AQ002 (409), AQ003, AQ004 e AQ005 (422), AQ006 (409).")]
    [Authorize(Policy = Policies.OperateOrders)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Confirm(long id, CancellationToken cancellationToken) =>
        Ok(await orders.ConfirmAsync(id, cancellationToken));

    [HttpPost("{id:long}/cancel")]
    [EndpointSummary("Cancela um pedido")]
    [EndpointDescription("Executa a procedure sp_cancel_order. Pedido confirmado tem o estoque devolvido uma única vez; pedido pendente só muda de status. Erros: AQ001 (404), AQ002 (409).")]
    [Authorize(Policy = Policies.OperateOrders)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(long id, CancellationToken cancellationToken) =>
        Ok(await orders.CancelAsync(id, cancellationToken));
}
