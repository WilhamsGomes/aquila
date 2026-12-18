using Aquila.Api.Authorization;
using Aquila.Api.Contracts.Products;
using Aquila.Application.Common;
using Aquila.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize(Policy = Policies.ViewData)]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] ProductQuery query, CancellationToken cancellationToken) =>
        Ok(await products.ListAsync(
            new ProductFilter(query.Search, query.CategoryId, query.Active, query.CriticalStock, query.Page, query.PageSize),
            cancellationToken));

    [HttpGet("{id:long}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken) =>
        Ok(await products.GetAsync(id, cancellationToken));

    [HttpPost]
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
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        await products.SetActiveAsync(id, false, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/activate")]
    [Authorize(Policy = Policies.ManageRegistrations)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(long id, CancellationToken cancellationToken)
    {
        await products.SetActiveAsync(id, true, cancellationToken);
        return NoContent();
    }
}
