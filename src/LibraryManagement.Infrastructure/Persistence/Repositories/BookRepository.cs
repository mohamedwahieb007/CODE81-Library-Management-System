using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Persistence.Repositories;

public class BookRepository : GenericRepository<Book>, IBookRepository
{
    private const int MaxPageSize = 100;

    public BookRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Book?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(b => b.Publisher)
            .Include(b => b.Category)
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<Book?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<Book?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.ISBN == isbn, cancellationToken);
    }

    public async Task<PagedResult<Book>> SearchPagedAsync(
        BookSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = criteria.PageNumber < 1 ? 1 : criteria.PageNumber;
        var pageSize = criteria.PageSize < 1 ? 10 : Math.Min(criteria.PageSize, MaxPageSize);

        IQueryable<Book> query = DbSet
            .AsNoTracking()
            .Include(b => b.Publisher)
            .Include(b => b.Category)
            .Include(b => b.Authors);

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var term = criteria.Search.Trim();
            query = query.Where(b => b.Title.Contains(term) || b.ISBN.Contains(term));
        }

        if (criteria.AuthorId.HasValue)
        {
            query = query.Where(b => b.Authors.Any(a => a.Id == criteria.AuthorId.Value));
        }

        if (criteria.PublisherId.HasValue)
        {
            query = query.Where(b => b.PublisherId == criteria.PublisherId.Value);
        }

        if (criteria.CategoryId.HasValue)
        {
            query = query.Where(b => b.CategoryId == criteria.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Language))
        {
            var language = criteria.Language.Trim();
            query = query.Where(b => b.Language != null && b.Language == language);
        }

        if (criteria.Status.HasValue)
        {
            query = query.Where(b => b.Status == criteria.Status.Value);
        }

        var totalRecords = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(b => b.Title)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Book>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<bool> HasBorrowingTransactionsAsync(int bookId, CancellationToken cancellationToken = default)
    {
        return await Context.BorrowingTransactions
            .AnyAsync(t => t.BookId == bookId, cancellationToken);
    }
}
