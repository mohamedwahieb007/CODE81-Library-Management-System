using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Users;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IUserService
{
    Task<ServiceResult<IReadOnlyList<UserResponse>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<UserResponse>> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<ServiceResult<UserResponse>> CreateAsync(
        UserCreateRequest request,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserResponse>> UpdateAsync(
        string id,
        UserUpdateRequest request,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserResponse>> DeactivateAsync(
        string id,
        string performedByUserId,
        string performedByUserName,
        CancellationToken cancellationToken = default);
}
