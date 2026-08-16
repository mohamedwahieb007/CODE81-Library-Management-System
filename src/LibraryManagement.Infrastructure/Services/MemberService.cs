using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Members;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class MemberService : IMemberService
{
    private readonly IGenericRepository<Member> _members;
    private readonly ApplicationDbContext _context;

    public MemberService(IGenericRepository<Member> members, ApplicationDbContext context)
    {
        _members = members;
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<MemberResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var members = await _members.GetAllAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<MemberResponse>>.Ok(members.Select(Map).ToList());
    }

    public async Task<ServiceResult<MemberResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberResponse>.NotFound("Member not found.");
        }

        return ServiceResult<MemberResponse>.Ok(Map(member));
    }

    public async Task<ServiceResult<MemberResponse>> CreateAsync(
        MemberCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        if (await EmailExistsAsync(email, excludeId: null, cancellationToken))
        {
            return ServiceResult<MemberResponse>.Conflict("A member with this email already exists.");
        }

        var member = new Member
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = TrimToNull(request.PhoneNumber),
            Address = TrimToNull(request.Address),
            MembershipDate = request.MembershipDate ?? DateTime.UtcNow,
            IsActive = request.IsActive
        };

        await _members.AddAsync(member, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<MemberResponse>.Created(Map(member));
    }

    public async Task<ServiceResult<MemberResponse>> UpdateAsync(
        int id,
        MemberUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberResponse>.NotFound("Member not found.");
        }

        var email = request.Email.Trim();

        if (await EmailExistsAsync(email, excludeId: id, cancellationToken))
        {
            return ServiceResult<MemberResponse>.Conflict("A member with this email already exists.");
        }

        member.FullName = request.FullName.Trim();
        member.Email = email;
        member.PhoneNumber = TrimToNull(request.PhoneNumber);
        member.Address = TrimToNull(request.Address);
        member.MembershipDate = request.MembershipDate;
        member.IsActive = request.IsActive;

        _members.Update(member);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<MemberResponse>.Ok(Map(member));
    }

    public async Task<ServiceResult<MemberResponse>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberResponse>.NotFound("Member not found.");
        }

        if (await _context.BorrowingTransactions.AnyAsync(t => t.MemberId == id, cancellationToken))
        {
            return ServiceResult<MemberResponse>.Conflict(
                "Cannot delete member because they have borrowing transaction history.");
        }

        _members.Remove(member);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<MemberResponse>.Ok(Map(member), "Member deleted.");
    }

    private async Task<bool> EmailExistsAsync(
        string email,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        return await _context.Members
            .AnyAsync(m => m.Email == email && m.Id != excludeId, cancellationToken);
    }

    private static MemberResponse Map(Member member) => new()
    {
        Id = member.Id,
        FullName = member.FullName,
        Email = member.Email,
        PhoneNumber = member.PhoneNumber,
        Address = member.Address,
        MembershipDate = member.MembershipDate,
        IsActive = member.IsActive,
        CreatedAt = member.CreatedAt,
        UpdatedAt = member.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
