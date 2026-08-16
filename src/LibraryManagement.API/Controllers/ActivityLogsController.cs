using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/activity-logs")]
public class ActivityLogsController : ControllerBase
{
    private readonly IActivityLogService _activityLogs;

    public ActivityLogsController(IActivityLogService activityLogs)
    {
        _activityLogs = activityLogs;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => ApiResponse.FromResult(this, await _activityLogs.GetPagedAsync(pageNumber, pageSize, cancellationToken));
}
