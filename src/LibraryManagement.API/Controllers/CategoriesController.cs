using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Categories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories)
    {
        _categories = categories;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.GetAllAsync(cancellationToken));

    [HttpGet("tree")]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetTree(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.GetTreeAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Create([FromBody] CategoryCreateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryUpdateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _categories.DeleteAsync(id, cancellationToken));
}
