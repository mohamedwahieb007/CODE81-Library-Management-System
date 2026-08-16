using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Users;

public class UserUpdateRequest
{
    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Required]
    [StringLength(50)]
    public string Role { get; set; } = string.Empty;
}
