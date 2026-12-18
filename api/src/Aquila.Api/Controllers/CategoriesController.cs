using Aquila.Api.Authorization;
using Aquila.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Tags("Categorias")]
[Route("api/categories")]
[Authorize(Policy = Policies.ViewData)]
public class CategoriesController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista as categorias")]
    [EndpointDescription("Ordenadas por nome. Use active para filtrar por situação.")]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] bool? active, CancellationToken cancellationToken) =>
        Ok(await categories.ListAsync(active, cancellationToken));
}
