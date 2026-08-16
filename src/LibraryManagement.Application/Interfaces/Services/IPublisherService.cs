using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Publishers;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IPublisherService
{
    Task<ServiceResult<IReadOnlyList<PublisherResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<PublisherResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<PublisherResponse>> CreateAsync(PublisherCreateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PublisherResponse>> UpdateAsync(int id, PublisherUpdateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PublisherResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
