using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Category>> GetAllWithHierarchyAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetByIdWithChildrenAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> WouldCreateCycleAsync(
        int categoryId,
        int candidateParentId,
        CancellationToken cancellationToken = default)
    {
        if (categoryId == candidateParentId)
        {
            return true;
        }

        // Walk upward from the candidate parent. If we reach categoryId, assigning
        // that parent would create a cycle.
        var currentId = candidateParentId;
        var visited = new HashSet<int>();

        while (true)
        {
            if (!visited.Add(currentId))
            {
                // Existing corrupt cycle in data — treat as unsafe.
                return true;
            }

            if (currentId == categoryId)
            {
                return true;
            }

            var parentId = await DbSet
                .AsNoTracking()
                .Where(c => c.Id == currentId)
                .Select(c => c.ParentCategoryId)
                .FirstOrDefaultAsync(cancellationToken);

            if (parentId is null)
            {
                return false;
            }

            currentId = parentId.Value;
        }
    }

    public async Task<bool> NameExistsAsync(
        string name,
        int? parentCategoryId,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking().Where(c => c.Name == name);

        query = parentCategoryId.HasValue
            ? query.Where(c => c.ParentCategoryId == parentCategoryId.Value)
            : query.Where(c => c.ParentCategoryId == null);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }
}
