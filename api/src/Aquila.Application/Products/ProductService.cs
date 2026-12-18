using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Exceptions;
using Aquila.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Aquila.Application.Products;

public class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    ILogger<ProductService> logger)
{
    public Task<PagedResult<ProductDto>> ListAsync(ProductFilter filter, CancellationToken cancellationToken = default) =>
        products.ListAsync(filter, cancellationToken);

    public async Task<ProductDto> GetAsync(long id, CancellationToken cancellationToken = default) =>
        await products.GetAsync(id, cancellationToken) ?? throw NotFound(id);

    public async Task<ProductDto> CreateAsync(CreateProductInput input, CancellationToken cancellationToken = default)
    {
        var product = new Product(input.CategoryId, input.Sku, input.Name, input.Price, input.StockQuantity, input.MinStock);
        await EnsureCategoryAsync(product.CategoryId, cancellationToken);
        await EnsureUniqueSkuAsync(product.Sku, null, cancellationToken);

        products.Add(product);
        if (product.StockQuantity > 0)
            products.AddStockMovement(StockMovement.InitialStock(product));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Produto {ProductId} ({Sku}) cadastrado com estoque inicial {StockQuantity}", product.Id, product.Sku, product.StockQuantity);

        return await GetAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(long id, UpdateProductInput input, CancellationToken cancellationToken = default)
    {
        var product = await products.FindAsync(id, cancellationToken) ?? throw NotFound(id);

        if (product.CategoryId != input.CategoryId)
            await EnsureCategoryAsync(input.CategoryId, cancellationToken);

        product.Update(input.CategoryId, input.Sku, input.Name, input.Price, input.MinStock);
        await EnsureUniqueSkuAsync(product.Sku, id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Produto {ProductId} atualizado", id);

        return await GetAsync(id, cancellationToken);
    }

    public async Task SetActiveAsync(long id, bool active, CancellationToken cancellationToken = default)
    {
        var product = await products.FindAsync(id, cancellationToken) ?? throw NotFound(id);

        if (product.Active == active)
            return;

        if (active)
            product.Activate();
        else
            product.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Produto {ProductId} {Action}", id, active ? "reativado" : "inativado");
    }

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await categories.GetAsync(categoryId, cancellationToken);

        if (category is null)
            throw new BusinessRuleException($"Categoria {categoryId} não encontrada.");
        if (!category.Active)
            throw new BusinessRuleException($"A categoria '{category.Name}' está inativa.");
    }

    private async Task EnsureUniqueSkuAsync(string sku, long? exceptId, CancellationToken cancellationToken)
    {
        if (await products.SkuExistsAsync(sku, exceptId, cancellationToken))
            throw new ConflictException($"Já existe um produto com o SKU '{sku}'.");
    }

    private static NotFoundException NotFound(long id) => new($"Produto {id} não encontrado.");
}
