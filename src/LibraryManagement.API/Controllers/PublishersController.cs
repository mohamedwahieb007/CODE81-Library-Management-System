using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Publishers;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PublishersController : ControllerBase
{
    private readonly IPublisherService _publishers;

    public PublishersController(IPublisherService publishers)
    {
        _publishers = publishers;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _publishers.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogRead)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _publishers.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Create([FromBody] PublisherCreateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _publishers.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Update(int id, [FromBody] PublisherUpdateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _publishers.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.CatalogWrite)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _publishers.DeleteAsync(id, cancellationToken));
}
