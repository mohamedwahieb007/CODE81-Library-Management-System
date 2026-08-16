using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.ActivityLogs;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class ActivityLogService : IActivityLogService
{
    private const int MaxPageSize = 100;

    private readonly ApplicationDbContext _context;

    public ActivityLogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task StageLogAsync(
        string? userId,
        string? userName,
        string action,
        string? entityType,
        string? entityId,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        var log = new ActivityLog
        {
            UserId = userId,
            UserName = userName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            Timestamp = DateTime.UtcNow
        };

        await _context.ActivityLogs.AddAsync(log, cancellationToken);
    }

    public async Task<ServiceResult<PagedResult<ActivityLogResponse>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 10;
        pageSize = Math.Min(pageSize, MaxPageSize);

        var query = _context.ActivityLogs.AsNoTracking();

        var totalRecords = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(l => l.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new ActivityLogResponse
            {
                Id = l.Id,
                UserId = l.UserId,
                UserName = l.UserName,
                Action = l.Action,
                EntityType = l.EntityType,
                EntityId = l.EntityId,
                Details = l.Details,
                Timestamp = l.Timestamp
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PagedResult<ActivityLogResponse>>.Ok(new PagedResult<ActivityLogResponse>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords
        });
    }
}
