using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Categories;

namespace LibraryManagement.Application.Interfaces.Services;

public interface ICategoryService
{
    Task<ServiceResult<IReadOnlyList<CategoryResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<CategoryTreeResponse>>> GetTreeAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryResponse>> CreateAsync(CategoryCreateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryResponse>> UpdateAsync(int id, CategoryUpdateRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
