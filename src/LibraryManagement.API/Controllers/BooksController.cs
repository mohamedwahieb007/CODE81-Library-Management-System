using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Application.DTOs.Books;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IBookService _books;

    public BooksController(IBookService books)
    {
        _books = books;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] int? authorId,
        [FromQuery] int? publisherId,
        [FromQuery] int? categoryId,
        [FromQuery] string? language,
        [FromQuery] BookStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var criteria = new BookSearchCriteria
        {
            Search = search,
            AuthorId = authorId,
            PublisherId = publisherId,
            CategoryId = categoryId,
            Language = language,
            Status = status,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _books.SearchAsync(criteria, cancellationToken);
        return ApiResponse.FromResult(this, result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _books.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Create([FromBody] BookCreateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _books.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Update(int id, [FromBody] BookUpdateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _books.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _books.DeleteAsync(id, cancellationToken));
}
