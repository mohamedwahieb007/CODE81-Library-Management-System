using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Users;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _activityLog;
    private readonly ApplicationDbContext _context;

    public UserService(
        UserManager<ApplicationUser> userManager,
        IActivityLogService activityLog,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _activityLog = activityLog;
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<UserResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        var responses = new List<UserResponse>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            responses.Add(Map(user, roles));
        }

        return ServiceResult<IReadOnlyList<UserResponse>>.Ok(responses);
    }

    public async Task<ServiceResult<UserResponse>> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<UserResponse>.NotFound("User not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ServiceResult<UserResponse>.Ok(Map(user, roles));
    }

    public async Task<ServiceResult<UserResponse>> CreateAsync(
        UserCreateRequest request,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidRole(request.Role))
        {
            return ServiceResult<UserResponse>.BadRequest(
                $"Role must be one of: {string.Join(", ", AppRoles.All)}.");
        }

        var email = request.Email.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return ServiceResult<UserResponse>.Conflict("A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(createResult));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(roleResult));
        }

        await _activityLog.StageLogAsync(
            performedByUserId,
            performedByUserName,
            ActivityActions.UserCreated,
            EntityTypes.User,
            user.Id,
            $"Email={email}, Role={request.Role}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserResponse>.Created(Map(user, [request.Role]));
    }

    public async Task<ServiceResult<UserResponse>> UpdateAsync(
        string id,
        UserUpdateRequest request,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidRole(request.Role))
        {
            return ServiceResult<UserResponse>.BadRequest(
                $"Role must be one of: {string.Join(", ", AppRoles.All)}.");
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<UserResponse>.NotFound("User not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault() ?? string.Empty;
        var wasActive = user.IsActive;

        if (!request.IsActive && id == performedByUserId)
        {
            return ServiceResult<UserResponse>.Conflict("You cannot deactivate your own account.");
        }

        if (!request.IsActive && wasActive
            && await IsLastActiveAdministratorAsync(user, currentRole, cancellationToken))
        {
            return ServiceResult<UserResponse>.Conflict("Cannot deactivate the last active administrator.");
        }

        if (currentRole != request.Role
            && await IsLastActiveAdministratorAsync(user, currentRole, cancellationToken)
            && request.Role != AppRoles.Administrator)
        {
            return ServiceResult<UserResponse>.Conflict("Cannot remove the last active administrator role.");
        }

        user.FullName = request.FullName.Trim();
        user.IsActive = request.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(updateResult));
        }

        if (currentRole != request.Role)
        {
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(removeResult));
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, request.Role);
            if (!addResult.Succeeded)
            {
                return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(addResult));
            }

            await _activityLog.StageLogAsync(
                performedByUserId,
                performedByUserName,
                ActivityActions.RoleChanged,
                EntityTypes.User,
                user.Id,
                $"From={currentRole}, To={request.Role}",
                cancellationToken);
        }

        if (!request.IsActive && wasActive)
        {
            await _activityLog.StageLogAsync(
                performedByUserId,
                performedByUserName,
                ActivityActions.UserDeactivated,
                EntityTypes.User,
                user.Id,
                $"Email={user.Email}",
                cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserResponse>.Ok(Map(user, [request.Role]));
    }

    public async Task<ServiceResult<UserResponse>> DeactivateAsync(
        string id,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default)
    {
        if (id == performedByUserId)
        {
            return ServiceResult<UserResponse>.Conflict("You cannot deactivate your own account.");
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<UserResponse>.NotFound("User not found.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<UserResponse>.Conflict("User is already deactivated.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var currentRole = roles.FirstOrDefault() ?? string.Empty;

        if (await IsLastActiveAdministratorAsync(user, currentRole, cancellationToken))
        {
            return ServiceResult<UserResponse>.Conflict("Cannot deactivate the last active administrator.");
        }

        user.IsActive = false;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return ServiceResult<UserResponse>.BadRequest(FormatIdentityErrors(updateResult));
        }

        await _activityLog.StageLogAsync(
            performedByUserId,
            performedByUserName,
            ActivityActions.UserDeactivated,
            EntityTypes.User,
            user.Id,
            $"Email={user.Email}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserResponse>.Ok(Map(user, roles), "User deactivated.");
    }

    private async Task<bool> IsLastActiveAdministratorAsync(
        ApplicationUser user,
        string currentRole,
        CancellationToken cancellationToken)
    {
        if (currentRole != AppRoles.Administrator || !user.IsActive)
        {
            return false;
        }

        var adminRoleId = await _context.Roles
            .Where(r => r.Name == AppRoles.Administrator)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminRoleId is null)
        {
            return false;
        }

        var activeAdminCount = await (
            from ur in _context.UserRoles
            join u in _context.Users on ur.UserId equals u.Id
            where ur.RoleId == adminRoleId && u.IsActive
            select u.Id
        ).CountAsync(cancellationToken);

        return activeAdminCount <= 1;
    }

    private static bool IsValidRole(string role)
        => AppRoles.All.Contains(role);

    private static string FormatIdentityErrors(IdentityResult result)
        => string.Join("; ", result.Errors.Select(e => e.Description));

    private static UserResponse Map(ApplicationUser user, IList<string> roles) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FullName = user.FullName,
        IsActive = user.IsActive,
        Role = roles.FirstOrDefault() ?? string.Empty,
        CreatedAt = user.CreatedAt
    };
}
