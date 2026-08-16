using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Publishers;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class PublisherService : IPublisherService
{
    private readonly IGenericRepository<Publisher> _publishers;
    private readonly ApplicationDbContext _context;

    public PublisherService(IGenericRepository<Publisher> publishers, ApplicationDbContext context)
    {
        _publishers = publishers;
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<PublisherResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var publishers = await _publishers.GetAllAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<PublisherResponse>>.Ok(publishers.Select(Map).ToList());
    }

    public async Task<ServiceResult<PublisherResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var publisher = await _publishers.GetByIdAsync(id, cancellationToken);
        if (publisher is null)
        {
            return ServiceResult<PublisherResponse>.NotFound("Publisher not found.");
        }

        return ServiceResult<PublisherResponse>.Ok(Map(publisher));
    }

    public async Task<ServiceResult<PublisherResponse>> CreateAsync(
        PublisherCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var publisher = new Publisher
        {
            Name = request.Name.Trim(),
            Address = TrimToNull(request.Address),
            ContactEmail = TrimToNull(request.ContactEmail)
        };

        await _publishers.AddAsync(publisher, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<PublisherResponse>.Created(Map(publisher));
    }

    public async Task<ServiceResult<PublisherResponse>> UpdateAsync(
        int id,
        PublisherUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var publisher = await _publishers.GetByIdAsync(id, cancellationToken);
        if (publisher is null)
        {
            return ServiceResult<PublisherResponse>.NotFound("Publisher not found.");
        }

        publisher.Name = request.Name.Trim();
        publisher.Address = TrimToNull(request.Address);
        publisher.ContactEmail = TrimToNull(request.ContactEmail);

        _publishers.Update(publisher);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<PublisherResponse>.Ok(Map(publisher));
    }

    public async Task<ServiceResult<PublisherResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var publisher = await _publishers.GetByIdAsync(id, cancellationToken);
        if (publisher is null)
        {
            return ServiceResult<PublisherResponse>.NotFound("Publisher not found.");
        }

        var isReferenced = await _context.Books
            .AnyAsync(b => b.PublisherId == id, cancellationToken);

        if (isReferenced)
        {
            return ServiceResult<PublisherResponse>.Conflict(
                "Cannot delete publisher because one or more books still reference this publisher.");
        }

        _publishers.Remove(publisher);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<PublisherResponse>.Ok(Map(publisher), "Publisher deleted.");
    }

    private static PublisherResponse Map(Publisher publisher) => new()
    {
        Id = publisher.Id,
        Name = publisher.Name,
        Address = publisher.Address,
        ContactEmail = publisher.ContactEmail,
        CreatedAt = publisher.CreatedAt,
        UpdatedAt = publisher.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
