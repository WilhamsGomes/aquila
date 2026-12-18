using System.ComponentModel.DataAnnotations;

namespace Aquila.Api.Contracts.Auth;

public record LoginRequest(
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    string Email,
    [Required(ErrorMessage = "A senha é obrigatória.")]
    string Password);
