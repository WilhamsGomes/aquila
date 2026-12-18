using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Aquila.Api.Contracts.Common;

public abstract class PageQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior ou igual a 1.")]
    [Description("Página, a partir de 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "O tamanho da página deve estar entre 1 e 100.")]
    [Description("Itens por página, de 1 a 100.")]
    public int PageSize { get; init; } = 20;
}
