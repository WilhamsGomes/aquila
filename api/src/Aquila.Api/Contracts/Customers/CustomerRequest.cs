using System.ComponentModel.DataAnnotations;

namespace Aquila.Api.Contracts.Customers;

public record CustomerRequest(
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
    string Name,
    [Required(ErrorMessage = "O documento é obrigatório.")]
    [StringLength(20, ErrorMessage = "O documento deve ter no máximo 20 caracteres.")]
    string Document,
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")]
    string? Email,
    [StringLength(20, ErrorMessage = "O telefone deve ter no máximo 20 caracteres.")]
    string? Phone);
