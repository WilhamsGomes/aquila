namespace Aquila.Application.Dashboard;

public record SalesKpis(decimal Revenue, long Orders, decimal AverageTicket, long ActiveCustomers);

public record DashboardSummaryDto(
    DashboardPeriod Period,
    DashboardPeriod PreviousPeriod,
    SalesKpis Current,
    SalesKpis Previous,
    decimal? RevenueGrowth,
    decimal? OrdersGrowth,
    decimal? AverageTicketGrowth,
    decimal? ActiveCustomersGrowth,
    long CriticalStockProducts);

public record RevenueEvolutionDto(
    RevenueGranularity Granularity,
    DashboardPeriod Period,
    DashboardPeriod PreviousPeriod,
    IReadOnlyList<RevenuePoint> Current,
    IReadOnlyList<RevenuePoint> Previous);

public record SalesTotals
{
    public decimal Revenue { get; init; }
    public long Orders { get; init; }
    public long ActiveCustomers { get; init; }
}

public record RevenuePoint
{
    public DateOnly Period { get; init; }
    public decimal Revenue { get; init; }
    public long Orders { get; init; }
}

public record TopProductDto
{
    public long Position { get; init; }
    public long ProductId { get; init; }
    public string Sku { get; init; } = "";
    public string ProductName { get; init; } = "";
    public string CategoryName { get; init; } = "";
    public long Units { get; init; }
    public decimal Revenue { get; init; }
    public decimal UnitShare { get; init; }
    public long? PreviousPosition { get; init; }
    public long? PreviousUnits { get; init; }
}

public record CategoryRevenueDto
{
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public long Units { get; init; }
    public decimal Revenue { get; init; }
    public decimal RevenueShare { get; init; }
}

public record ProductSalesRow
{
    public long ProductId { get; init; }
    public string Sku { get; init; } = "";
    public string ProductName { get; init; } = "";
    public string CategoryName { get; init; } = "";
    public long Orders { get; init; }
    public long Units { get; init; }
    public decimal GrossAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal NetAmount { get; init; }
}

public record CustomerSalesRow
{
    public long CustomerId { get; init; }
    public string CustomerName { get; init; } = "";
    public string CustomerDocument { get; init; } = "";
    public long Orders { get; init; }
    public long Units { get; init; }
    public decimal GrossAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal NetAmount { get; init; }
}

public record OrderSalesRow
{
    public long OrderId { get; init; }
    public DateTime OrderDate { get; init; }
    public long CustomerId { get; init; }
    public string CustomerName { get; init; } = "";
    public long Items { get; init; }
    public long Units { get; init; }
    public decimal GrossAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal NetAmount { get; init; }
}

public record StockForecastRow
{
    public long ProductId { get; init; }
    public string Sku { get; init; } = "";
    public string ProductName { get; init; } = "";
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public int StockQuantity { get; init; }
    public int MinStock { get; init; }
    public long UnitsSold { get; init; }
    public decimal DailyDemand { get; init; }
    public decimal CoverageDays { get; init; }
    public DateOnly StockoutDate { get; init; }
}

public record StockForecastDto(DateOnly ReferenceDate, int WindowDays, int HorizonDays, IReadOnlyList<StockForecastRow> Items);
