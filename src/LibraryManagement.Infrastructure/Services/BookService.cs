using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Books;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class BookService : IBookService
{
    private readonly IBookRepository _books;
    private readonly ApplicationDbContext _context;

    public BookService(IBookRepository books, ApplicationDbContext context)
    {
        _books = books;
        _context = context;
    }

    public async Task<ServiceResult<PagedResult<BookResponse>>> SearchAsync(
        BookSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var page = await _books.SearchPagedAsync(criteria, cancellationToken);

        return ServiceResult<PagedResult<BookResponse>>.Ok(new PagedResult<BookResponse>
        {
            Items = page.Items.Select(Map).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        });
    }

    public async Task<ServiceResult<BookResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdWithDetailsAsync(id, cancellationToken);
        if (book is null)
        {
            return ServiceResult<BookResponse>.NotFound("Book not found.");
        }

        return ServiceResult<BookResponse>.Ok(Map(book));
    }

    public async Task<ServiceResult<BookResponse>> CreateAsync(
        BookCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var isbn = request.ISBN.Trim();

        var validation = await ValidateRelationshipsAndIsbnAsync(
            isbn,
            request.PublisherId,
            request.CategoryId,
            request.AuthorIds,
            excludeBookId: null,
            cancellationToken);

        if (validation is not null)
        {
            return validation;
        }

        var authors = await LoadAuthorsAsync(request.AuthorIds, cancellationToken);
        if (authors is null)
        {
            return ServiceResult<BookResponse>.NotFound("One or more authors were not found.");
        }

        var book = new Book
        {
            Title = request.Title.Trim(),
            ISBN = isbn,
            Edition = TrimToNull(request.Edition),
            Language = TrimToNull(request.Language),
            PublicationYear = request.PublicationYear,
            Summary = TrimToNull(request.Summary),
            CoverImageUrl = TrimToNull(request.CoverImageUrl),
            PublisherId = request.PublisherId,
            CategoryId = request.CategoryId,
            Status = BookStatus.Available
        };

        foreach (var author in authors)
        {
            book.Authors.Add(author);
        }

        await _books.AddAsync(book, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var created = await _books.GetByIdWithDetailsAsync(book.Id, cancellationToken);
        return ServiceResult<BookResponse>.Created(Map(created!));
    }

    public async Task<ServiceResult<BookResponse>> UpdateAsync(
        int id,
        BookUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdForUpdateAsync(id, cancellationToken);
        if (book is null)
        {
            return ServiceResult<BookResponse>.NotFound("Book not found.");
        }

        var isbn = request.ISBN.Trim();

        var validation = await ValidateRelationshipsAndIsbnAsync(
            isbn,
            request.PublisherId,
            request.CategoryId,
            request.AuthorIds,
            excludeBookId: id,
            cancellationToken);

        if (validation is not null)
        {
            return validation;
        }

        var authors = await LoadAuthorsAsync(request.AuthorIds, cancellationToken);
        if (authors is null)
        {
            return ServiceResult<BookResponse>.NotFound("One or more authors were not found.");
        }

        book.Title = request.Title.Trim();
        book.ISBN = isbn;
        book.Edition = TrimToNull(request.Edition);
        book.Language = TrimToNull(request.Language);
        book.PublicationYear = request.PublicationYear;
        book.Summary = TrimToNull(request.Summary);
        book.CoverImageUrl = TrimToNull(request.CoverImageUrl);
        book.PublisherId = request.PublisherId;
        book.CategoryId = request.CategoryId;

        book.Authors.Clear();
        foreach (var author in authors)
        {
            book.Authors.Add(author);
        }

        _books.Update(book);
        await _context.SaveChangesAsync(cancellationToken);

        var updated = await _books.GetByIdWithDetailsAsync(id, cancellationToken);
        return ServiceResult<BookResponse>.Ok(Map(updated!));
    }

    public async Task<ServiceResult<BookResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdWithDetailsAsync(id, cancellationToken);
        if (book is null)
        {
            return ServiceResult<BookResponse>.NotFound("Book not found.");
        }

        if (await _books.HasBorrowingTransactionsAsync(id, cancellationToken))
        {
            return ServiceResult<BookResponse>.Conflict(
                "Cannot delete book because it has borrowing transaction history.");
        }

        var tracked = await _books.GetByIdForUpdateAsync(id, cancellationToken);
        _books.Remove(tracked!);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<BookResponse>.Ok(Map(book), "Book deleted.");
    }

    private async Task<ServiceResult<BookResponse>?> ValidateRelationshipsAndIsbnAsync(
        string isbn,
        int publisherId,
        int categoryId,
        IReadOnlyList<int> authorIds,
        int? excludeBookId,
        CancellationToken cancellationToken)
    {
        var existingIsbn = await _books.GetByIsbnAsync(isbn, cancellationToken);
        if (existingIsbn is not null && existingIsbn.Id != excludeBookId)
        {
            return ServiceResult<BookResponse>.Conflict("A book with this ISBN already exists.");
        }

        if (!await _context.Publishers.AnyAsync(p => p.Id == publisherId, cancellationToken))
        {
            return ServiceResult<BookResponse>.NotFound("Publisher not found.");
        }

        if (!await _context.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            return ServiceResult<BookResponse>.NotFound("Category not found.");
        }

        var distinctAuthorIds = authorIds.Distinct().ToList();
        if (distinctAuthorIds.Count != authorIds.Count)
        {
            return ServiceResult<BookResponse>.BadRequest("Author IDs must be unique.");
        }

        var foundAuthors = await _context.Authors
            .Where(a => distinctAuthorIds.Contains(a.Id))
            .CountAsync(cancellationToken);

        if (foundAuthors != distinctAuthorIds.Count)
        {
            return ServiceResult<BookResponse>.NotFound("One or more authors were not found.");
        }

        return null;
    }

    private async Task<List<Author>?> LoadAuthorsAsync(
        IReadOnlyList<int> authorIds,
        CancellationToken cancellationToken)
    {
        var distinctIds = authorIds.Distinct().ToList();
        var authors = await _context.Authors
            .Where(a => distinctIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        return authors.Count == distinctIds.Count ? authors : null;
    }

    private static BookResponse Map(Book book) => new()
    {
        Id = book.Id,
        Title = book.Title,
        ISBN = book.ISBN,
        Edition = book.Edition,
        Language = book.Language,
        PublicationYear = book.PublicationYear,
        Summary = book.Summary,
        CoverImageUrl = book.CoverImageUrl,
        Status = book.Status,
        PublisherId = book.PublisherId,
        PublisherName = book.Publisher?.Name ?? string.Empty,
        CategoryId = book.CategoryId,
        CategoryName = book.Category?.Name ?? string.Empty,
        Authors = book.Authors
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .Select(a => new BookAuthorResponse
            {
                Id = a.Id,
                FirstName = a.FirstName,
                LastName = a.LastName
            })
            .ToList(),
        CreatedAt = book.CreatedAt,
        UpdatedAt = book.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
