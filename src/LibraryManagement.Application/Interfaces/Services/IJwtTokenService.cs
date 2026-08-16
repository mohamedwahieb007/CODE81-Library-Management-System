using LibraryManagement.Domain.Entities;

namespace LibraryManagement.Application.Interfaces.Services;

public interface IJwtTokenService
{
    Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(ApplicationUser user);
}
