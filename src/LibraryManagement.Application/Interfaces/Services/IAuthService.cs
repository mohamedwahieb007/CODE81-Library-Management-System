using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Auth;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IAuthService
{
    Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CurrentUserResponse>> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default);
}
