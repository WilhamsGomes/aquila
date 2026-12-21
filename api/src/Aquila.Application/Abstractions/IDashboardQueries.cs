using Aquila.Application.Common;
using Aquila.Application.Dashboard;

namespace Aquila.Application.Abstractions;

public interface IDashboardQueries
{
    Task<SalesTotals> GetTotalsAsync(DashboardFilter filter, CancellationToken cancellationToken = default);

    Task<long> CountCriticalStockAsync(long? productId, int? categoryId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RevenuePoint>> GetRevenueSeriesAsync(
        DashboardFilter filter,
        RevenueGranularity granularity,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(
        DashboardFilter filter,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryRevenueDto>> GetRevenueByCategoryAsync(
        DashboardFilter filter,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ProductSalesRow>> GetProductSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CustomerSalesRow>> GetCustomerSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OrderSalesRow>> GetOrderSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockForecastRow>> GetStockForecastAsync(
        DateOnly referenceDate,
        int windowDays,
        int horizonDays,
        int? categoryId,
        CancellationToken cancellationToken = default);
}
