using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Members;

public class MemberCreateRequest
{
    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    public DateTime? MembershipDate { get; set; }

    public bool IsActive { get; set; } = true;
}
