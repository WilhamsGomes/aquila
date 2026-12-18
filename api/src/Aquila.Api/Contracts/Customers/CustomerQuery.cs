using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;

namespace Aquila.Api.Contracts.Customers;

public class CustomerQuery : PageQuery
{
    [StringLength(100, ErrorMessage = "A busca deve ter no máximo 100 caracteres.")]
    public string? Search { get; init; }

    public bool? Active { get; init; }
}
