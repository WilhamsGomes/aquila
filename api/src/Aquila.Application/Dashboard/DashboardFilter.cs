using Aquila.Application.Orders;

namespace Aquila.Application.Dashboard;

public record DashboardFilterInput(DateOnly? From, DateOnly? To, long? CustomerId, long? ProductId, int? CategoryId);

public record DashboardFilter(DateOnly From, DateOnly To, long? CustomerId, long? ProductId, int? CategoryId)
{
    public int Days => To.DayNumber - From.DayNumber + 1;

    public bool HasItemFilter => ProductId is not null || CategoryId is not null;

    public DashboardFilter PreviousPeriod() => this with { From = From.AddDays(-Days), To = From.AddDays(-1) };
}

public record DashboardPeriod(DateOnly From, DateOnly To);

public enum RevenueGranularity
{
    Day,
    Month
}

public enum DashboardSortField
{
    NetAmount,
    GrossAmount,
    DiscountAmount,
    Units,
    Orders,
    Name,
    OrderDate
}

public record DashboardSort(DashboardSortField Field, SortDirection Direction);

public record DashboardPage(int Page, int PageSize);

public record StockForecastInput(int? WindowDays, int? HorizonDays, int? CategoryId);
