using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Interfaces.Repositories;

public interface ICategoryRepository : IGenericRepository<Category>
{
    Task<IReadOnlyList<Category>> GetAllWithHierarchyAsync(CancellationToken cancellationToken = default);

    Task<Category?> GetByIdWithChildrenAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true if candidateParentId is the category itself or any of its descendants.
    /// Used to prevent hierarchy cycles.
    /// </summary>
    Task<bool> WouldCreateCycleAsync(int categoryId, int candidateParentId, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(
        string name,
        int? parentCategoryId,
        int? excludeId = null,
        CancellationToken cancellationToken = default);
}
