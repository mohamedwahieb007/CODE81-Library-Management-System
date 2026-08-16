using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Books;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IBookService
{
    Task<ServiceResult<PagedResult<BookResponse>>> SearchAsync(
        BookSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BookResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<BookResponse>> CreateAsync(
        BookCreateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BookResponse>> UpdateAsync(
        int id,
        BookUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BookResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
