using Aquila.Api.Authorization;
using Aquila.Api.Contracts.Products;
using Aquila.Application.Common;
using Aquila.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Tags("Produtos")]
[Route("api/products")]
[Authorize(Policy = Policies.ViewData)]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista produtos com busca, filtros e paginação")]
    [EndpointDescription("search procura no nome e no SKU. criticalStock=true traz produtos com estoque menor ou igual ao mínimo. Ordenado por nome.")]
    [ProducesResponseType<PagedResult<ProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] ProductQuery query, CancellationToken cancellationToken) =>
        Ok(await products.ListAsync(
            new ProductFilter(query.Search, query.CategoryId, query.Active, query.CriticalStock, query.Page, query.PageSize),
            cancellationToken));

    [HttpGet("{id:long}")]
    [EndpointSummary("Busca um produto pelo id")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken) =>
        Ok(await products.GetAsync(id, cancellationToken));

    [HttpPost]
    [EndpointSummary("Cadastra um produto")]
    [EndpointDescription("O SKU é gravado em maiúsculas e precisa ser único. O estoque inicial gera uma movimentação ADJUSTMENT; depois disso o estoque só muda na confirmação e no cancelamento de pedidos.")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await products.CreateAsync(
            new CreateProductInput(request.CategoryId, request.Sku, request.Name, request.Price, request.StockQuantity, request.MinStock),
            cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    [HttpPut("{id:long}")]
    [EndpointSummary("Atualiza um produto")]
    [EndpointDescription("Não altera o estoque.")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(long id, UpdateProductRequest request, CancellationToken cancellationToken) =>
        Ok(await products.UpdateAsync(
            id,
            new UpdateProductInput(request.CategoryId, request.Sku, request.Name, request.Price, request.MinStock),
            cancellationToken));

    [HttpPost("{id:long}/deactivate")]
    [EndpointSummary("Inativa um produto")]
    [EndpointDescription("Produto inativo não entra em novos pedidos, e pedidos pendentes com ele não podem ser confirmados (AQ005).")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        await products.SetActiveAsync(id, false, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/activate")]
    [EndpointSummary("Reativa um produto")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(long id, CancellationToken cancellationToken)
    {
        await products.SetActiveAsync(id, true, cancellationToken);
        return NoContent();
    }
}
