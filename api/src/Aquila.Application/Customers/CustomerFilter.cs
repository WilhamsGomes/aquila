namespace Aquila.Application.Customers;

public record CustomerFilter(string? Search, bool? Active, int Page, int PageSize);
