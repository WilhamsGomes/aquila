using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;
using Aquila.Application.Orders;
using Aquila.Domain.Enums;

namespace Aquila.Api.Contracts.Orders;

public class OrderQuery : PageQuery, IValidatableObject
{
    [Description("Data inicial, inclusiva (AAAA-MM-DD), no fuso America/Sao_Paulo.")]
    public DateOnly? From { get; init; }

    [Description("Data final, inclusiva (AAAA-MM-DD), no fuso America/Sao_Paulo.")]
    public DateOnly? To { get; init; }

    [Description("Situação do pedido.")]
    public OrderStatus? Status { get; init; }

    [Description("Id do cliente.")]
    public long? CustomerId { get; init; }

    [Description("Campo de ordenação.")]
    public OrderSortField SortBy { get; init; } = OrderSortField.OrderDate;

    [Description("Direção da ordenação.")]
    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
            yield return new ValidationResult("A data inicial não pode ser maior que a data final.", [nameof(From), nameof(To)]);
    }
}
