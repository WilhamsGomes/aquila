namespace Aquila.Application.Products;

public record CreateProductInput(int CategoryId, string Sku, string Name, decimal Price, int StockQuantity, int MinStock);

public record UpdateProductInput(int CategoryId, string Sku, string Name, decimal Price, int MinStock);
