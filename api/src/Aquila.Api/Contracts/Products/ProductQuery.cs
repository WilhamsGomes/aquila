using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;

namespace Aquila.Api.Contracts.Products;

public class ProductQuery : PageQuery
{
    [StringLength(100, ErrorMessage = "A busca deve ter no máximo 100 caracteres.")]
    [Description("Trecho do nome ou do SKU.")]
    public string? Search { get; init; }

    [Description("Id da categoria.")]
    public int? CategoryId { get; init; }

    [Description("Filtra por situação. Vazio traz ativos e inativos.")]
    public bool? Active { get; init; }

    [Description("true traz só produtos com estoque menor ou igual ao mínimo.")]
    public bool? CriticalStock { get; init; }
}
