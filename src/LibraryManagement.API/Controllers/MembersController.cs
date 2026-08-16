using LibraryManagement.API.Common.ApiResponse;
using LibraryManagement.Application.DTOs.Members;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly IMemberService _members;

    public MembersController(IMemberService members)
    {
        _members = members;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.MemberRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _members.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.MemberRead)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _members.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = AppRoles.MemberWrite)]
    public async Task<IActionResult> Create([FromBody] MemberCreateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _members.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.MemberWrite)]
    public async Task<IActionResult> Update(int id, [FromBody] MemberUpdateRequest request, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _members.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.MemberWrite)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ApiResponse.FromResult(this, await _members.DeleteAsync(id, cancellationToken));
}
