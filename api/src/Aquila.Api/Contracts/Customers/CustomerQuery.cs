using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;

namespace Aquila.Api.Contracts.Customers;

public class CustomerQuery : PageQuery
{
    [StringLength(100, ErrorMessage = "A busca deve ter no máximo 100 caracteres.")]
    [Description("Trecho do nome ou do e-mail, ou começo do documento.")]
    public string? Search { get; init; }

    [Description("Filtra por situação. Vazio traz ativos e inativos.")]
    public bool? Active { get; init; }
}
