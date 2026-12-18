using Aquila.Application.Abstractions;
using Aquila.Application.Categories;
using Aquila.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Aquila.Infrastructure.Repositories;

public class CategoryRepository(AppDbContext db) : ICategoryRepository
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(bool? active, CancellationToken cancellationToken = default) =>
        await db.Categories
            .AsNoTracking()
            .Where(c => active == null || c.Active == active)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Active))
            .ToListAsync(cancellationToken);

    public Task<CategoryDto?> GetAsync(int id, CancellationToken cancellationToken = default) =>
        db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Active))
            .FirstOrDefaultAsync(cancellationToken);
}
