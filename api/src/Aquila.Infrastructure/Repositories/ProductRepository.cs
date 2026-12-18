using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Products;
using Aquila.Domain.Entities;
using Aquila.Infrastructure.Persistence;
using Aquila.Infrastructure.Persistence.Querying;
using Microsoft.EntityFrameworkCore;

namespace Aquila.Infrastructure.Repositories;

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<PagedResult<ProductDto>> ListAsync(ProductFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Products.AsNoTracking();

        if (filter.Active is { } active)
            query = query.Where(p => p.Active == active);

        if (filter.CategoryId is { } categoryId)
            query = query.Where(p => p.CategoryId == categoryId);

        if (filter.CriticalStock is { } critical)
            query = query.Where(p => (p.StockQuantity <= p.MinStock) == critical);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = LikePattern.Contains(filter.Search.Trim());
            query = query.Where(p => EF.Functions.ILike(p.Name, text) || EF.Functions.ILike(p.Sku, text));
        }

        return query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(ProductDto.Projection)
            .ToPagedResultAsync(filter.Page, filter.PageSize, cancellationToken);
    }

    public Task<ProductDto?> GetAsync(long id, CancellationToken cancellationToken = default) =>
        db.Products.AsNoTracking().Where(p => p.Id == id).Select(ProductDto.Projection).FirstOrDefaultAsync(cancellationToken);

    public Task<Product?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Product>> FindManyAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default) =>
        await db.Products.Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, long? exceptId, CancellationToken cancellationToken = default) =>
        db.Products.AnyAsync(p => p.Sku == sku && p.Id != exceptId, cancellationToken);

    public void Add(Product product) => db.Products.Add(product);

    public void AddStockMovement(StockMovement movement) => db.StockMovements.Add(movement);
}
