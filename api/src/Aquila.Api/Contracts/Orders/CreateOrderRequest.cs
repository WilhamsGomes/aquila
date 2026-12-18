using System.ComponentModel.DataAnnotations;

namespace Aquila.Api.Contracts.Orders;

public record CreateOrderRequest(
    [Range(1, long.MaxValue, ErrorMessage = "O cliente é obrigatório.")]
    long CustomerId,
    [Required(ErrorMessage = "Os itens são obrigatórios.")]
    [MinLength(1, ErrorMessage = "O pedido deve ter ao menos um item.")]
    [MaxLength(100, ErrorMessage = "O pedido pode ter no máximo 100 itens.")]
    List<CreateOrderItemRequest> Items);

public record CreateOrderItemRequest(
    [Range(1, long.MaxValue, ErrorMessage = "O produto é obrigatório.")]
    long ProductId,
    [Range(1, 10000, ErrorMessage = "A quantidade deve estar entre 1 e 10000.")]
    int Quantity);
