using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Aquila.Application.Dashboard;
using Aquila.Application.Orders;

namespace Aquila.Api.Contracts.Dashboard;

public class DashboardQuery : IValidatableObject
{
    [Description("Data inicial, inclusiva (AAAA-MM-DD), no fuso America/Sao_Paulo. Padrão: 29 dias antes da data final.")]
    public DateOnly? From { get; init; }

    [Description("Data final, inclusiva (AAAA-MM-DD). Padrão: hoje.")]
    public DateOnly? To { get; init; }

    [Description("Id do cliente.")]
    public long? CustomerId { get; init; }

    [Description("Id do produto.")]
    public long? ProductId { get; init; }

    [Description("Id da categoria.")]
    public int? CategoryId { get; init; }

    public DashboardFilterInput ToInput() => new(From, To, CustomerId, ProductId, CategoryId);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
            yield return new ValidationResult("A data inicial não pode ser maior que a data final.", [nameof(From), nameof(To)]);
    }
}

public class DashboardEvolutionQuery : DashboardQuery
{
    [Description("Day ou Month. Padrão: Day até 62 dias, Month acima disso.")]
    public RevenueGranularity? Granularity { get; init; }
}

public class DashboardSortedQuery : DashboardQuery
{
    [Description("Campo de ordenação. Padrão: NetAmount.")]
    public DashboardSortField SortBy { get; init; } = DashboardSortField.NetAmount;

    [Description("Direção da ordenação. Padrão: Desc.")]
    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public DashboardSort ToSort() => new(SortBy, SortDirection);
}

public class DashboardPagedQuery : DashboardSortedQuery
{
    [Description("Página, a partir de 1.")]
    [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior ou igual a 1.")]
    public int Page { get; init; } = 1;

    [Description("Itens por página, de 1 a 100.")]
    [Range(1, 100, ErrorMessage = "O tamanho da página deve estar entre 1 e 100.")]
    public int PageSize { get; init; } = 20;

    public DashboardPage ToPage() => new(Page, PageSize);
}
