using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Authors;

public class AuthorUpdateRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Biography { get; set; }
}
