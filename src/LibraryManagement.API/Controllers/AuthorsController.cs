using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Authors;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthorsController : ControllerBase
{
    private readonly IAuthorService _authors;

    public AuthorsController(IAuthorService authors)
    {
        _authors = authors;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _authors.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _authors.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Create([FromBody] AuthorCreateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _authors.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Update(int id, [FromBody] AuthorUpdateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _authors.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _authors.DeleteAsync(id, cancellationToken));
}
