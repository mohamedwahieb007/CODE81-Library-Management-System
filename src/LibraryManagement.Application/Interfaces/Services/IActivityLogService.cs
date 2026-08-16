using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.ActivityLogs;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IActivityLogService
{
    /// <summary>
    /// Stages an activity log entry. Does not call SaveChanges — the caller commits.
    /// </summary>
    Task StageLogAsync(
        string? userId,
        string? userName,
        string action,
        string? entityType,
        string? entityId,
        string? details = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResult<ActivityLogResponse>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
