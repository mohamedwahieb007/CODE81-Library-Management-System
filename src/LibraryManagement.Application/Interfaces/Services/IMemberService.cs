using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Members;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IMemberService
{
    Task<ServiceResult<IReadOnlyList<MemberResponse>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<MemberResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<MemberResponse>> CreateAsync(
        MemberCreateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MemberResponse>> UpdateAsync(
        int id,
        MemberUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MemberResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
