using System.ComponentModel.DataAnnotations;
using Aquila.Api.Contracts.Common;
using Aquila.Application.Orders;
using Aquila.Domain.Enums;

namespace Aquila.Api.Contracts.Orders;

public class OrderQuery : PageQuery, IValidatableObject
{
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    public OrderStatus? Status { get; init; }

    public long? CustomerId { get; init; }

    public OrderSortField SortBy { get; init; } = OrderSortField.OrderDate;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
            yield return new ValidationResult("A data inicial não pode ser maior que a data final.", [nameof(From), nameof(To)]);
    }
}
