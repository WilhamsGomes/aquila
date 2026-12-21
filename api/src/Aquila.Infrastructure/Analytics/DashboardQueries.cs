using System.Data.Common;
using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Dashboard;
using Aquila.Application.Orders;
using Aquila.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Aquila.Infrastructure.Analytics;

public class DashboardQueries(AppDbContext db) : IDashboardQueries
{
    private sealed record SalesSource(string View, string OrdersExpression);

    private static readonly SalesSource Items = new("vw_sales_items", "count(DISTINCT s.order_id)");
    private static readonly SalesSource ByPeriod = new("vw_sales_by_period", "sum(s.order_count)");
    private static readonly SalesSource ByProduct = new("vw_sales_by_product", "sum(s.order_count)");
    private static readonly SalesSource ByCustomer = new("vw_sales_by_customer", "sum(s.order_count)");

    private DbConnection Connection => db.Database.GetDbConnection();

    public Task<SalesTotals> GetTotalsAsync(DashboardFilter filter, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);

        var sql = filter.HasItemFilter
            ? $"""
                SELECT count(DISTINCT s.order_id)                            AS orders,
                       coalesce(sum(s.net_amount), 0)                        AS revenue,
                       count(DISTINCT s.customer_id) FILTER (WHERE c.active) AS active_customers
                FROM vw_sales_items s
                JOIN customers c ON c.id = s.customer_id
                WHERE {where}
                """
            : $"""
                SELECT coalesce(sum(s.order_count), 0)                                 AS orders,
                       coalesce(sum(s.net_amount), 0)                                  AS revenue,
                       count(DISTINCT s.customer_id) FILTER (WHERE s.customer_active)  AS active_customers
                FROM vw_sales_by_customer s
                WHERE {where}
                """;

        return Connection.QuerySingleAsync<SalesTotals>(Command(sql, parameters, cancellationToken));
    }

    public Task<long> CountCriticalStockAsync(long? productId, int? categoryId, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        var conditions = new List<string> { "p.active", "p.stock_quantity <= p.min_stock" };

        if (productId is { } product)
        {
            conditions.Add("p.id = @ProductId");
            parameters.Add("ProductId", product);
        }
        if (categoryId is { } category)
        {
            conditions.Add("p.category_id = @CategoryId");
            parameters.Add("CategoryId", category);
        }

        var sql = $"SELECT count(*) FROM products p WHERE {string.Join(" AND ", conditions)}";
        return Connection.ExecuteScalarAsync<long>(Command(sql, parameters, cancellationToken));
    }

    public async Task<IReadOnlyList<RevenuePoint>> GetRevenueSeriesAsync(
        DashboardFilter filter,
        RevenueGranularity granularity,
        CancellationToken cancellationToken = default)
    {
        var source = filter.HasItemFilter ? Items : filter.CustomerId is not null ? ByCustomer : ByPeriod;
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);

        var (bucket, step, start) = granularity == RevenueGranularity.Day
            ? ("s.sale_date", "1 day", filter.From)
            : ("date_trunc('month', s.sale_date)::date", "1 month", new DateOnly(filter.From.Year, filter.From.Month, 1));
        parameters.Add("BucketStart", start);

        var sql = $"""
            WITH buckets AS (
                SELECT g::date AS bucket
                FROM generate_series(@BucketStart::timestamp, @To::timestamp, interval '{step}') g
            ),
            sales AS (
                SELECT {bucket}                   AS bucket,
                       sum(s.net_amount)          AS revenue,
                       {source.OrdersExpression}  AS orders
                FROM {source.View} s
                WHERE {where}
                GROUP BY 1
            )
            SELECT b.bucket                    AS period,
                   coalesce(sa.revenue, 0)     AS revenue,
                   coalesce(sa.orders, 0)      AS orders
            FROM buckets b
            LEFT JOIN sales sa ON sa.bucket = b.bucket
            ORDER BY b.bucket
            """;

        return (await Connection.QueryAsync<RevenuePoint>(Command(sql, parameters, cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(
        DashboardFilter filter,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var source = ProductSource(filter);
        var parameters = new DynamicParameters();
        var currentWhere = Where(filter, parameters);
        var previousWhere = Where(filter.PreviousPeriod(), parameters, "Previous");
        parameters.Add("Limit", limit);

        var sql = $"""
            WITH current_sales AS (
                SELECT s.product_id,
                       sum(s.units)      AS units,
                       sum(s.net_amount) AS revenue
                FROM {source.View} s
                WHERE {currentWhere}
                GROUP BY s.product_id
            ),
            previous_sales AS (
                SELECT s.product_id,
                       sum(s.units)                              AS units,
                       rank() OVER (ORDER BY sum(s.units) DESC)  AS position
                FROM {source.View} s
                WHERE {previousWhere}
                GROUP BY s.product_id
            ),
            ranked AS (
                SELECT cs.product_id,
                       cs.units,
                       cs.revenue,
                       rank() OVER (ORDER BY cs.units DESC)                   AS position,
                       round(100.0 * cs.units / sum(cs.units) OVER (), 2)     AS unit_share
                FROM current_sales cs
            )
            SELECT r.position,
                   r.product_id,
                   p.sku,
                   p.name       AS product_name,
                   c.name       AS category_name,
                   r.units,
                   r.revenue,
                   r.unit_share,
                   ps.position  AS previous_position,
                   ps.units     AS previous_units
            FROM ranked r
            JOIN products p ON p.id = r.product_id
            JOIN categories c ON c.id = p.category_id
            LEFT JOIN previous_sales ps ON ps.product_id = r.product_id
            ORDER BY r.position, r.revenue DESC, r.product_id
            LIMIT @Limit
            """;

        return (await Connection.QueryAsync<TopProductDto>(Command(sql, parameters, cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<CategoryRevenueDto>> GetRevenueByCategoryAsync(
        DashboardFilter filter,
        CancellationToken cancellationToken = default)
    {
        var source = ProductSource(filter);
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);

        var sql = $"""
            SELECT s.category_id,
                   c.name                AS category_name,
                   sum(s.units)          AS units,
                   sum(s.net_amount)     AS revenue,
                   coalesce(round(100 * sum(s.net_amount) / nullif(sum(sum(s.net_amount)) OVER (), 0), 2), 0) AS revenue_share
            FROM {source.View} s
            JOIN categories c ON c.id = s.category_id
            WHERE {where}
            GROUP BY s.category_id, c.name
            ORDER BY revenue DESC, c.name
            """;

        return (await Connection.QueryAsync<CategoryRevenueDto>(Command(sql, parameters, cancellationToken))).AsList();
    }

    public Task<PagedResult<ProductSalesRow>> GetProductSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        var source = ProductSource(filter);
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);
        var orderBy = OrderBy(sort, "product_name", "s.product_id");

        var sql = $"""
            SELECT s.product_id,
                   p.sku,
                   p.name                     AS product_name,
                   c.name                     AS category_name,
                   {source.OrdersExpression}  AS orders,
                   sum(s.units)               AS units,
                   sum(s.gross_amount)        AS gross_amount,
                   sum(s.discount_amount)     AS discount_amount,
                   sum(s.net_amount)          AS net_amount
            FROM {source.View} s
            JOIN products p ON p.id = s.product_id
            JOIN categories c ON c.id = p.category_id
            WHERE {where}
            GROUP BY s.product_id, p.sku, p.name, c.name
            ORDER BY {orderBy}
            {Limit(page, parameters)}
            """;
        var countSql = $"SELECT count(DISTINCT s.product_id) FROM {source.View} s WHERE {where}";

        return PagedAsync<ProductSalesRow>(sql, countSql, parameters, page, cancellationToken);
    }

    public Task<PagedResult<CustomerSalesRow>> GetCustomerSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        var source = filter.HasItemFilter ? Items : ByCustomer;
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);
        var orderBy = OrderBy(sort, "customer_name", "s.customer_id");

        var sql = $"""
            SELECT s.customer_id,
                   cu.name                    AS customer_name,
                   cu.document                AS customer_document,
                   {source.OrdersExpression}  AS orders,
                   sum(s.units)               AS units,
                   sum(s.gross_amount)        AS gross_amount,
                   sum(s.discount_amount)     AS discount_amount,
                   sum(s.net_amount)          AS net_amount
            FROM {source.View} s
            JOIN customers cu ON cu.id = s.customer_id
            WHERE {where}
            GROUP BY s.customer_id, cu.name, cu.document
            ORDER BY {orderBy}
            {Limit(page, parameters)}
            """;
        var countSql = $"SELECT count(DISTINCT s.customer_id) FROM {source.View} s WHERE {where}";

        return PagedAsync<CustomerSalesRow>(sql, countSql, parameters, page, cancellationToken);
    }

    public Task<PagedResult<OrderSalesRow>> GetOrderSalesAsync(
        DashboardFilter filter,
        DashboardSort sort,
        DashboardPage? page,
        CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        var where = Where(filter, parameters);
        var orderBy = OrderBy(sort, "customer_name", "s.order_id");

        var sql = $"""
            SELECT s.order_id,
                   s.order_date,
                   s.customer_id,
                   cu.name                 AS customer_name,
                   count(*)                AS items,
                   sum(s.units)            AS units,
                   sum(s.gross_amount)     AS gross_amount,
                   sum(s.discount_amount)  AS discount_amount,
                   sum(s.net_amount)       AS net_amount
            FROM vw_sales_items s
            JOIN customers cu ON cu.id = s.customer_id
            WHERE {where}
            GROUP BY s.order_id, s.order_date, s.customer_id, cu.name
            ORDER BY {orderBy}
            {Limit(page, parameters)}
            """;
        var countSql = $"SELECT count(DISTINCT s.order_id) FROM vw_sales_items s WHERE {where}";

        return PagedAsync<OrderSalesRow>(sql, countSql, parameters, page, cancellationToken);
    }

    private static SalesSource ProductSource(DashboardFilter filter) =>
        filter.CustomerId is not null ? Items : ByProduct;

    private static string Where(DashboardFilter filter, DynamicParameters parameters, string suffix = "")
    {
        var conditions = new List<string> { $"s.sale_date BETWEEN @From{suffix} AND @To{suffix}" };
        parameters.Add($"From{suffix}", filter.From);
        parameters.Add($"To{suffix}", filter.To);

        if (filter.CustomerId is { } customerId)
        {
            conditions.Add($"s.customer_id = @CustomerId{suffix}");
            parameters.Add($"CustomerId{suffix}", customerId);
        }
        if (filter.ProductId is { } productId)
        {
            conditions.Add($"s.product_id = @ProductId{suffix}");
            parameters.Add($"ProductId{suffix}", productId);
        }
        if (filter.CategoryId is { } categoryId)
        {
            conditions.Add($"s.category_id = @CategoryId{suffix}");
            parameters.Add($"CategoryId{suffix}", categoryId);
        }

        return string.Join(" AND ", conditions);
    }

    private static string OrderBy(DashboardSort sort, string nameColumn, string tieBreaker)
    {
        var column = sort.Field switch
        {
            DashboardSortField.GrossAmount => "gross_amount",
            DashboardSortField.DiscountAmount => "discount_amount",
            DashboardSortField.Units => "units",
            DashboardSortField.Orders => "orders",
            DashboardSortField.Name => nameColumn,
            DashboardSortField.OrderDate => "order_date",
            _ => "net_amount"
        };
        var direction = sort.Direction == SortDirection.Asc ? "ASC" : "DESC";

        return $"{column} {direction}, {tieBreaker} {direction}";
    }

    private static string Limit(DashboardPage? page, DynamicParameters parameters)
    {
        if (page is null)
            return string.Empty;

        parameters.Add("Limit", page.PageSize);
        parameters.Add("Offset", (page.Page - 1) * page.PageSize);
        return "LIMIT @Limit OFFSET @Offset";
    }

    private async Task<PagedResult<T>> PagedAsync<T>(
        string sql,
        string countSql,
        DynamicParameters parameters,
        DashboardPage? page,
        CancellationToken cancellationToken)
    {
        var rows = (await Connection.QueryAsync<T>(Command(sql, parameters, cancellationToken))).AsList();
        var total = page is null
            ? rows.Count
            : await Connection.ExecuteScalarAsync<int>(Command(countSql, parameters, cancellationToken));

        return page is null
            ? new PagedResult<T>(rows, 1, Math.Max(rows.Count, 1), total)
            : new PagedResult<T>(rows, page.Page, page.PageSize, total);
    }

    public async Task<IReadOnlyList<StockForecastRow>> GetStockForecastAsync(
        DateOnly referenceDate,
        int windowDays,
        int horizonDays,
        int? categoryId,
        CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("ReferenceDate", referenceDate);
        parameters.Add("WindowDays", windowDays);
        parameters.Add("HorizonDays", horizonDays);

        var conditions = new List<string> { "f.daily_demand > 0", "f.coverage_days <= @HorizonDays" };
        if (categoryId is { } category)
        {
            conditions.Add("f.category_id = @CategoryId");
            parameters.Add("CategoryId", category);
        }

        var sql = $"""
            SELECT f.*
            FROM fn_stock_forecast(@ReferenceDate, @WindowDays) f
            WHERE {string.Join(" AND ", conditions)}
            ORDER BY f.coverage_days, f.daily_demand DESC, f.product_id
            """;

        var rows = await Connection.QueryAsync<StockForecastRow>(Command(sql, parameters, cancellationToken));
        return rows.AsList();
    }

    private static CommandDefinition Command(string sql, DynamicParameters parameters, CancellationToken cancellationToken) =>
        new(sql, parameters, cancellationToken: cancellationToken);
}
