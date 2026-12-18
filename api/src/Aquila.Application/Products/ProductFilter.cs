namespace Aquila.Application.Products;

public record ProductFilter(string? Search, int? CategoryId, bool? Active, bool? CriticalStock, int Page, int PageSize);
