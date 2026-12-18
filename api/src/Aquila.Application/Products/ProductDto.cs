using System.Linq.Expressions;
using Aquila.Domain.Entities;

namespace Aquila.Application.Products;

public record ProductDto(
    long Id,
    int CategoryId,
    string CategoryName,
    string Sku,
    string Name,
    decimal Price,
    int StockQuantity,
    int MinStock,
    bool IsStockCritical,
    bool Active,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static readonly Expression<Func<Product, ProductDto>> Projection = p =>
        new ProductDto(
            p.Id,
            p.CategoryId,
            p.Category.Name,
            p.Sku,
            p.Name,
            p.Price,
            p.StockQuantity,
            p.MinStock,
            p.StockQuantity <= p.MinStock,
            p.Active,
            p.CreatedAt,
            p.UpdatedAt);
}
