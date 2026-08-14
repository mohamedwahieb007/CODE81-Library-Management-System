using Microsoft.AspNetCore.Identity;

namespace LibraryManagement.Domain.Entities;

/// <summary>
/// System user (Administrator, Librarian, or Staff).
/// Uses string Id from Identity — does not inherit BaseEntity.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
