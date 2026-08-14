using LibraryManagement.Application.Common.Results;
using LibraryManagement.Domain.Common;
using System.Linq.Expressions;

namespace LibraryManagement.Application.Interfaces.Repositories;

/// <summary>
/// Generic data-access contract. Does not call SaveChanges — the shared
/// EF Core DbContext (scoped per request) is the unit of work; services
/// commit via ApplicationDbContext.SaveChangesAsync.
/// </summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? filter = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Remove(T entity);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}
