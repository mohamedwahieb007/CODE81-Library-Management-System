using LibraryManagement.Application.Common.Results;
using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Interfaces.Repositories;

public interface IBookRepository : IGenericRepository<Book>
{
    Task<Book?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<Book?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);

    Task<PagedResult<Book>> SearchPagedAsync(
        BookSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<bool> HasBorrowingTransactionsAsync(int bookId, CancellationToken cancellationToken = default);
}
