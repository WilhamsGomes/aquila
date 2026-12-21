using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Domain.Exceptions;
using Aquila.Domain.Services;

namespace Aquila.Application.Dashboard;

public class DashboardService(IDashboardQueries queries, BusinessCalendar calendar)
{
    public const int DefaultPeriodDays = 30;
    public const int MaxPeriodDays = 731;
    public const int DailyGranularityMaxDays = 62;
    public const int TopProductsLimit = 10;
    public const int DefaultForecastWindowDays = 30;
    public const int DefaultForecastHorizonDays = 30;
    public const int MinForecastWindowDays = 7;
    public const int MaxForecastWindowDays = 180;
    public const int MaxForecastHorizonDays = 90;

    public DashboardFilter Normalize(DashboardFilterInput input)
    {
        var to = input.To ?? calendar.Today();
        var from = input.From ?? to.AddDays(-(DefaultPeriodDays - 1));

        if (from > to)
            throw new DomainException("A data inicial não pode ser maior que a data final.");

        var filter = new DashboardFilter(from, to, input.CustomerId, input.ProductId, input.CategoryId);
        if (filter.Days > MaxPeriodDays)
            throw new DomainException($"O período máximo é de {MaxPeriodDays} dias.");

        return filter;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(DashboardFilterInput input, CancellationToken cancellationToken = default)
    {
        var filter = Normalize(input);
        var previousFilter = filter.PreviousPeriod();

        var current = ToKpis(await queries.GetTotalsAsync(filter, cancellationToken));
        var previous = ToKpis(await queries.GetTotalsAsync(previousFilter, cancellationToken));
        var criticalStock = await queries.CountCriticalStockAsync(filter.ProductId, filter.CategoryId, cancellationToken);

        return new DashboardSummaryDto(
            ToPeriod(filter),
            ToPeriod(previousFilter),
            current,
            previous,
            Growth(current.Revenue, previous.Revenue),
            Growth(current.Orders, previous.Orders),
            Growth(current.AverageTicket, previous.AverageTicket),
            Growth(current.ActiveCustomers, previous.ActiveCustomers),
            criticalStock);
    }

    public async Task<RevenueEvolutionDto> GetRevenueEvolutionAsync(
        DashboardFilterInput input,
        RevenueGranularity? granularity,
        CancellationToken cancellationToken = default)
    {
        var filter = Normalize(input);
        var previousFilter = filter.PreviousPeriod();
        var resolved = granularity ?? (filter.Days <= DailyGranularityMaxDays ? RevenueGranularity.Day : RevenueGranularity.Month);

        return new RevenueEvolutionDto(
            resolved,
            ToPeriod(filter),
            ToPeriod(previousFilter),
            await queries.GetRevenueSeriesAsync(filter, resolved, cancellationToken),
            await queries.GetRevenueSeriesAsync(previousFilter, resolved, cancellationToken));
    }

    public Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(DashboardFilterInput input, CancellationToken cancellationToken = default) =>
        queries.GetTopProductsAsync(Normalize(input), TopProductsLimit, cancellationToken);

    public Task<IReadOnlyList<CategoryRevenueDto>> GetRevenueByCategoryAsync(DashboardFilterInput input, CancellationToken cancellationToken = default) =>
        queries.GetRevenueByCategoryAsync(Normalize(input), cancellationToken);

    public Task<PagedResult<ProductSalesRow>> GetProductSalesAsync(
        DashboardFilterInput input,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        EnsureSort(sort, DashboardSortField.OrderDate);
        return queries.GetProductSalesAsync(Normalize(input), sort, page, cancellationToken);
    }

    public Task<PagedResult<CustomerSalesRow>> GetCustomerSalesAsync(
        DashboardFilterInput input,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        EnsureSort(sort, DashboardSortField.OrderDate);
        return queries.GetCustomerSalesAsync(Normalize(input), sort, page, cancellationToken);
    }

    public Task<PagedResult<OrderSalesRow>> GetOrderSalesAsync(
        DashboardFilterInput input,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        EnsureSort(sort, DashboardSortField.Orders);
        return queries.GetOrderSalesAsync(Normalize(input), sort, page, cancellationToken);
    }

    public async Task<StockForecastDto> GetStockForecastAsync(StockForecastInput input, CancellationToken cancellationToken = default)
    {
        var windowDays = input.WindowDays ?? DefaultForecastWindowDays;
        var horizonDays = input.HorizonDays ?? DefaultForecastHorizonDays;

        if (windowDays is < MinForecastWindowDays or > MaxForecastWindowDays)
            throw new DomainException($"A janela de vendas deve ter entre {MinForecastWindowDays} e {MaxForecastWindowDays} dias.");
        if (horizonDays is < 1 or > MaxForecastHorizonDays)
            throw new DomainException($"O horizonte da previsão deve ter entre 1 e {MaxForecastHorizonDays} dias.");

        var today = calendar.Today();
        var items = await queries.GetStockForecastAsync(today, windowDays, horizonDays, input.CategoryId, cancellationToken);
        return new StockForecastDto(today, windowDays, horizonDays, items);
    }

    private static SalesKpis ToKpis(SalesTotals totals) => new(
        totals.Revenue,
        totals.Orders,
        totals.Orders == 0 ? 0m : Money.Round(totals.Revenue / totals.Orders),
        totals.ActiveCustomers);

    private static decimal? Growth(decimal current, decimal previous) =>
        previous == 0 ? null : Math.Round((current - previous) / previous * 100, 2, MidpointRounding.AwayFromZero);

    private static DashboardPeriod ToPeriod(DashboardFilter filter) => new(filter.From, filter.To);

    private static void EnsureSort(DashboardSort sort, DashboardSortField notAllowed)
    {
        if (sort.Field == notAllowed)
            throw new DomainException($"Ordenação por {sort.Field} não está disponível para esta tabela.");
    }
}
