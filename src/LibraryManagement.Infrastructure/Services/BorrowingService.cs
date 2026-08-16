using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Borrowing;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Infrastructure.Persistence;

namespace LibraryManagement.Infrastructure.Services;

public class BorrowingService : IBorrowingService
{
    private readonly IBorrowingRepository _borrowings;
    private readonly IBookRepository _books;
    private readonly IGenericRepository<Member> _members;
    private readonly IActivityLogService _activityLog;
    private readonly ApplicationDbContext _context;

    public BorrowingService(
        IBorrowingRepository borrowings,
        IBookRepository books,
        IGenericRepository<Member> members,
        IActivityLogService activityLog,
        ApplicationDbContext context)
    {
        _borrowings = borrowings;
        _books = books;
        _members = members;
        _activityLog = activityLog;
        _context = context;
    }

    public async Task<ServiceResult<BorrowingResponse>> BorrowAsync(
        BorrowRequest request,
        string processedByUserId,
        string processedByUserName,
        CancellationToken cancellationToken = default)
    {
        var borrowDate = DateTime.UtcNow;

        if (request.DueDate.Date < borrowDate.Date)
        {
            return ServiceResult<BorrowingResponse>.BadRequest("Due date cannot be before the borrow date.");
        }

        var book = await _books.GetByIdForUpdateAsync(request.BookId, cancellationToken);
        if (book is null)
        {
            return ServiceResult<BorrowingResponse>.NotFound("Book not found.");
        }

        if (book.Status != BookStatus.Available)
        {
            return ServiceResult<BorrowingResponse>.Conflict("Book is not available for borrowing.");
        }

        if (await _borrowings.GetActiveByBookIdAsync(request.BookId, cancellationToken) is not null)
        {
            return ServiceResult<BorrowingResponse>.Conflict("Book already has an active borrowing transaction.");
        }

        var member = await _members.GetByIdAsync(request.MemberId, cancellationToken);
        if (member is null)
        {
            return ServiceResult<BorrowingResponse>.NotFound("Member not found.");
        }

        if (!member.IsActive)
        {
            return ServiceResult<BorrowingResponse>.Conflict("Member is not active and cannot borrow books.");
        }

        var transaction = new BorrowingTransaction
        {
            BookId = request.BookId,
            MemberId = request.MemberId,
            ProcessedByUserId = processedByUserId,
            BorrowDate = borrowDate,
            DueDate = request.DueDate,
            Status = BorrowingStatus.Active,
            Notes = TrimToNull(request.Notes)
        };

        book.Status = BookStatus.Borrowed;

        await _borrowings.AddAsync(transaction, cancellationToken);
        _books.Update(book);

        // EntityId uses BookId (not transaction.Id) because the transaction key is assigned at SaveChangesAsync.
        await _activityLog.StageLogAsync(
            processedByUserId,
            processedByUserName,
            ActivityActions.Borrow,
            EntityTypes.BorrowingTransaction,
            request.BookId.ToString(),
            $"BookId={request.BookId}, MemberId={request.MemberId}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        var created = await _borrowings.GetByIdWithDetailsAsync(transaction.Id, cancellationToken);
        return ServiceResult<BorrowingResponse>.Created(Map(created!));
    }

    public async Task<ServiceResult<BorrowingResponse>> ReturnAsync(
        int transactionId,
        ReturnRequest request,
        string processedByUserId,
        string processedByUserName,
        CancellationToken cancellationToken = default)
    {
        var transaction = await _borrowings.GetByIdForUpdateAsync(transactionId, cancellationToken);
        if (transaction is null)
        {
            return ServiceResult<BorrowingResponse>.NotFound("Borrowing transaction not found.");
        }

        if (transaction.Status != BorrowingStatus.Active)
        {
            return ServiceResult<BorrowingResponse>.Conflict("This borrowing transaction has already been returned.");
        }

        var book = await _books.GetByIdForUpdateAsync(transaction.BookId, cancellationToken);
        if (book is null)
        {
            return ServiceResult<BorrowingResponse>.NotFound("Associated book not found.");
        }

        transaction.ReturnDate = DateTime.UtcNow;
        transaction.Status = BorrowingStatus.Returned;

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            transaction.Notes = string.IsNullOrWhiteSpace(transaction.Notes)
                ? request.Notes.Trim()
                : $"{transaction.Notes} | Return: {request.Notes.Trim()}";
        }

        book.Status = BookStatus.Available;

        _borrowings.Update(transaction);
        _books.Update(book);

        await _activityLog.StageLogAsync(
            processedByUserId,
            processedByUserName,
            ActivityActions.Return,
            EntityTypes.BorrowingTransaction,
            transactionId.ToString(),
            $"BookId={transaction.BookId}, MemberId={transaction.MemberId}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        var updated = await _borrowings.GetByIdWithDetailsAsync(transactionId, cancellationToken);
        return ServiceResult<BorrowingResponse>.Ok(Map(updated!));
    }

    public async Task<ServiceResult<BorrowingResponse>> GetByIdAsync(
        int id,
        string? restrictToProcessedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var transaction = await _borrowings.GetByIdWithDetailsAsync(id, cancellationToken);
        if (transaction is null)
        {
            return ServiceResult<BorrowingResponse>.NotFound("Borrowing transaction not found.");
        }

        if (restrictToProcessedByUserId is not null
            && transaction.ProcessedByUserId != restrictToProcessedByUserId)
        {
            return ServiceResult<BorrowingResponse>.Forbidden(
                "You do not have permission to view this borrowing record.");
        }

        return ServiceResult<BorrowingResponse>.Ok(Map(transaction));
    }

    public async Task<ServiceResult<PagedResult<BorrowingResponse>>> GetHistoryAsync(
        int pageNumber,
        int pageSize,
        BorrowingStatus? status = null,
        int? memberId = null,
        int? bookId = null,
        string? restrictToProcessedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var page = await _borrowings.GetPagedWithDetailsAsync(
            pageNumber,
            pageSize,
            status,
            memberId,
            bookId,
            restrictToProcessedByUserId,
            cancellationToken);

        return ServiceResult<PagedResult<BorrowingResponse>>.Ok(new PagedResult<BorrowingResponse>
        {
            Items = page.Items.Select(Map).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        });
    }

    public async Task<ServiceResult<IReadOnlyList<BorrowingResponse>>> GetOverdueAsync(
        CancellationToken cancellationToken = default)
    {
        var overdue = await _borrowings.GetOverdueAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<BorrowingResponse>>.Ok(overdue.Select(Map).ToList());
    }

    private static BorrowingResponse Map(BorrowingTransaction transaction) => new()
    {
        Id = transaction.Id,
        BookId = transaction.BookId,
        BookTitle = transaction.Book?.Title ?? string.Empty,
        BookIsbn = transaction.Book?.ISBN ?? string.Empty,
        MemberId = transaction.MemberId,
        MemberName = transaction.Member?.FullName ?? string.Empty,
        ProcessedByUserId = transaction.ProcessedByUserId,
        ProcessedByName = transaction.ProcessedBy?.FullName ?? string.Empty,
        BorrowDate = transaction.BorrowDate,
        DueDate = transaction.DueDate,
        ReturnDate = transaction.ReturnDate,
        Status = transaction.Status,
        Notes = transaction.Notes,
        CreatedAt = transaction.CreatedAt,
        UpdatedAt = transaction.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
