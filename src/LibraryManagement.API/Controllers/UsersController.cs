using System.Security.Claims;
using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Users;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.UserManagement)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _users.GetAllAsync(cancellationToken));

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _users.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] UserCreateRequest request, CancellationToken cancellationToken)
    {
        var (userId, userName) = GetCurrentUser();
        if (userId is null)
        {
            return Unauthorized();
        }

        return ApiResponse.FromResult(this, await _users.CreateAsync(request, userId, userName, cancellationToken));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UserUpdateRequest request, CancellationToken cancellationToken)
    {
        var (userId, userName) = GetCurrentUser();
        if (userId is null)
        {
            return Unauthorized();
        }

        return ApiResponse.FromResult(this, await _users.UpdateAsync(id, request, userId, userName, cancellationToken));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Deactivate(string id, CancellationToken cancellationToken)
    {
        var (userId, userName) = GetCurrentUser();
        if (userId is null)
        {
            return Unauthorized();
        }

        return ApiResponse.FromResult(this, await _users.DeactivateAsync(id, userId, userName, cancellationToken));
    }

    private (string? UserId, string UserName) GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "Unknown";
        return (userId, userName);
    }
}
