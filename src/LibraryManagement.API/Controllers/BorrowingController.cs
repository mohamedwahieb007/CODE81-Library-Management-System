using System.Security.Claims;
using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Borrowing;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/borrowing")]
public class BorrowingController : ControllerBase
{
    private readonly IBorrowingService _borrowings;

    public BorrowingController(IBorrowingService borrowings)
    {
        _borrowings = borrowings;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] BorrowingStatus? status = null,
        [FromQuery] int? memberId = null,
        [FromQuery] int? bookId = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetHistoryScope(out var scopeUserId, out var forbidden))
        {
            return forbidden!;
        }

        return ApiResponse.FromResult(this, await _borrowings.GetHistoryAsync(
            pageNumber, pageSize, status, memberId, bookId, scopeUserId, cancellationToken));
    }

    [HttpGet("overdue")]
    [Authorize(Roles = AppRoles.BorrowingRead)]
    public async Task<IActionResult> GetOverdue(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _borrowings.GetOverdueAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        if (!TryGetHistoryScope(out var scopeUserId, out var forbidden))
        {
            return forbidden!;
        }

        return ApiResponse.FromResult(this, await _borrowings.GetByIdAsync(id, scopeUserId, cancellationToken));
    }

    [HttpPost("borrow")]
    [Authorize(Roles = AppRoles.BorrowingWrite)]
    public async Task<IActionResult> Borrow([FromBody] BorrowRequest request, CancellationToken cancellationToken)
    {
        var (userId, userName) = GetCurrentUser();
        if (userId is null)
        {
            return Unauthorized();
        }

        return ApiResponse.FromResult(this, await _borrowings.BorrowAsync(
            request, userId, userName, cancellationToken));
    }

    [HttpPost("{id:int}/return")]
    [Authorize(Roles = AppRoles.BorrowingWrite)]
    public async Task<IActionResult> Return(int id, [FromBody] ReturnRequest request, CancellationToken cancellationToken)
    {
        var (userId, userName) = GetCurrentUser();
        if (userId is null)
        {
            return Unauthorized();
        }

        return ApiResponse.FromResult(this, await _borrowings.ReturnAsync(
            id, request, userId, userName, cancellationToken));
    }

    private bool TryGetHistoryScope(out string? restrictToProcessedByUserId, out IActionResult? forbiddenResult)
    {
        restrictToProcessedByUserId = null;
        forbiddenResult = null;

        if (User.IsInRole(AppRoles.Administrator) || User.IsInRole(AppRoles.Librarian))
        {
            return true;
        }

        if (User.IsInRole(AppRoles.Staff))
        {
            restrictToProcessedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return restrictToProcessedByUserId is not null;
        }

        forbiddenResult = Forbid();
        return false;
    }

    private (string? UserId, string UserName) GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "Unknown";
        return (userId, userName);
    }
}
