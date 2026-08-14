using LibraryManagement.Application.Common.Results;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Interfaces.Repositories;

public interface IBookRepository : IGenericRepository<Book>
{
    Task<Book?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);

    Task<PagedResult<Book>> GetPagedWithDetailsAsync(
        int pageNumber,
        int pageSize,
        BookStatus? status = null,
        int? categoryId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Book>> SearchAsync(
        string? title,
        string? author,
        string? category,
        CancellationToken cancellationToken = default);
}
