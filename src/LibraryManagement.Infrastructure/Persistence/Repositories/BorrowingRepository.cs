using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

public class BorrowingRepository : GenericRepository<BorrowingTransaction>, IBorrowingRepository
{
    private const int MaxPageSize = 100;

    public BorrowingRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<BorrowingTransaction?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(t => t.Book)
            .Include(t => t.Member)
            .Include(t => t.ProcessedBy)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<BorrowingTransaction?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.Book)
            .Include(t => t.Member)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<BorrowingTransaction?> GetActiveByBookIdAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .FirstOrDefaultAsync(
                t => t.BookId == bookId && t.Status == BorrowingStatus.Active,
                cancellationToken);
    }

    public async Task<PagedResult<BorrowingTransaction>> GetPagedWithDetailsAsync(
        int pageNumber,
        int pageSize,
        BorrowingStatus? status = null,
        int? memberId = null,
        int? bookId = null,
        string? processedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize < 1 ? 10 : Math.Min(pageSize, MaxPageSize);

        IQueryable<BorrowingTransaction> query = DbSet
            .AsNoTracking()
            .Include(t => t.Book)
            .Include(t => t.Member)
            .Include(t => t.ProcessedBy);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (memberId.HasValue)
        {
            query = query.Where(t => t.MemberId == memberId.Value);
        }

        if (bookId.HasValue)
        {
            query = query.Where(t => t.BookId == bookId.Value);
        }

        if (!string.IsNullOrWhiteSpace(processedByUserId))
        {
            query = query.Where(t => t.ProcessedByUserId == processedByUserId);
        }

        var totalRecords = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(t => t.BorrowDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<BorrowingTransaction>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<IReadOnlyList<BorrowingTransaction>> GetOverdueAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        return await DbSet
            .AsNoTracking()
            .Include(t => t.Book)
            .Include(t => t.Member)
            .Where(t => t.Status == BorrowingStatus.Active && t.DueDate < utcNow)
            .OrderBy(t => t.DueDate)
            .ToListAsync(cancellationToken);
    }
}
