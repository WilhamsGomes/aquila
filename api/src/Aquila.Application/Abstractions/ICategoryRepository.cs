using Aquila.Application.Categories;

namespace Aquila.Application.Abstractions;

public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(bool? active, CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetAsync(int id, CancellationToken cancellationToken = default);
}
