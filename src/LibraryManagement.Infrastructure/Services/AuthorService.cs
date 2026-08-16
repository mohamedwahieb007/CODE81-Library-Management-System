using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Authors;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class AuthorService : IAuthorService
{
    private readonly IGenericRepository<Author> _authors;
    private readonly ApplicationDbContext _context;

    public AuthorService(IGenericRepository<Author> authors, ApplicationDbContext context)
    {
        _authors = authors;
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<AuthorResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var authors = await _authors.GetAllAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<AuthorResponse>>.Ok(authors.Select(Map).ToList());
    }

    public async Task<ServiceResult<AuthorResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var author = await _authors.GetByIdAsync(id, cancellationToken);
        if (author is null)
        {
            return ServiceResult<AuthorResponse>.NotFound("Author not found.");
        }

        return ServiceResult<AuthorResponse>.Ok(Map(author));
    }

    public async Task<ServiceResult<AuthorResponse>> CreateAsync(
        AuthorCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var author = new Author
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Biography = TrimToNull(request.Biography)
        };

        await _authors.AddAsync(author, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<AuthorResponse>.Created(Map(author));
    }

    public async Task<ServiceResult<AuthorResponse>> UpdateAsync(
        int id,
        AuthorUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var author = await _authors.GetByIdAsync(id, cancellationToken);
        if (author is null)
        {
            return ServiceResult<AuthorResponse>.NotFound("Author not found.");
        }

        author.FirstName = request.FirstName.Trim();
        author.LastName = request.LastName.Trim();
        author.Biography = TrimToNull(request.Biography);

        _authors.Update(author);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<AuthorResponse>.Ok(Map(author));
    }

    public async Task<ServiceResult<AuthorResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var author = await _authors.GetByIdAsync(id, cancellationToken);
        if (author is null)
        {
            return ServiceResult<AuthorResponse>.NotFound("Author not found.");
        }

        var isReferenced = await _context.Books
            .AnyAsync(b => b.Authors.Any(a => a.Id == id), cancellationToken);

        if (isReferenced)
        {
            return ServiceResult<AuthorResponse>.Conflict(
                "Cannot delete author because one or more books still reference this author.");
        }

        _authors.Remove(author);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<AuthorResponse>.Ok(Map(author), "Author deleted.");
    }

    private static AuthorResponse Map(Author author) => new()
    {
        Id = author.Id,
        FirstName = author.FirstName,
        LastName = author.LastName,
        Biography = author.Biography,
        CreatedAt = author.CreatedAt,
        UpdatedAt = author.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
