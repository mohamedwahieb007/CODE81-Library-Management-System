using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Authors;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IAuthorService
{
    Task<ServiceResult<IReadOnlyList<AuthorResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthorResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthorResponse>> CreateAsync(AuthorCreateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthorResponse>> UpdateAsync(int id, AuthorUpdateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthorResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
