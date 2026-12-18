using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;

namespace Aquila.Api.Contracts.Products;

public class ProductQuery : PageQuery
{
    [StringLength(100, ErrorMessage = "A busca deve ter no máximo 100 caracteres.")]
    public string? Search { get; init; }

    public int? CategoryId { get; init; }

    public bool? Active { get; init; }

    public bool? CriticalStock { get; init; }
}
