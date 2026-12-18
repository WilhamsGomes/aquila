using Aquila.Application.Abstractions;

namespace Aquila.Application.Categories;

public class CategoryService(ICategoryRepository categories)
{
    public Task<IReadOnlyList<CategoryDto>> ListAsync(bool? active, CancellationToken cancellationToken = default) =>
        categories.ListAsync(active, cancellationToken);
}
