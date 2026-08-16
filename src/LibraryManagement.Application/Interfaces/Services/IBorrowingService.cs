using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Borrowing;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IBorrowingService
{
    Task<ServiceResult<BorrowingResponse>> BorrowAsync(
        BorrowRequest request,
        string processedByUserId,
        string processedByUserName,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BorrowingResponse>> ReturnAsync(
        int transactionId,
        ReturnRequest request,
        string processedByUserId,
        string processedByUserName,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BorrowingResponse>> GetByIdAsync(
        int id,
        string? restrictToProcessedByUserId = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<BorrowingResponse>>> GetHistoryAsync(
        int pageNumber,
        int pageSize,
        BorrowingStatus? status = null,
        int? memberId = null,
        int? bookId = null,
        string? restrictToProcessedByUserId = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<BorrowingResponse>>> GetOverdueAsync(
        CancellationToken cancellationToken = default);
}
