using Aquila.Application.Common;
using Aquila.Application.Products;
using Aquila.Domain.Entities;

namespace Aquila.Application.Abstractions;

public interface IProductRepository
{
    Task<PagedResult<ProductDto>> ListAsync(ProductFilter filter, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetAsync(long id, CancellationToken cancellationToken = default);
    Task<Product?> FindAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> FindManyAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default);
    Task<bool> SkuExistsAsync(string sku, long? exceptId, CancellationToken cancellationToken = default);
    void Add(Product product);
    void AddStockMovement(StockMovement movement);
}
