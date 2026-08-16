using LibraryManagement.Application.Common.Results;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Interfaces.Repositories;

public interface IBorrowingRepository : IGenericRepository<BorrowingTransaction>
{
    Task<BorrowingTransaction?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<BorrowingTransaction?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task<BorrowingTransaction?> GetActiveByBookIdAsync(int bookId, CancellationToken cancellationToken = default);

    Task<PagedResult<BorrowingTransaction>> GetPagedWithDetailsAsync(
        int pageNumber,
        int pageSize,
        BorrowingStatus? status = null,
        int? memberId = null,
        int? bookId = null,
        string? processedByUserId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BorrowingTransaction>> GetOverdueAsync(CancellationToken cancellationToken = default);
}
