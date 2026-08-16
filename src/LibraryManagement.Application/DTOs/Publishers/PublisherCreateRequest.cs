using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Publishers;

public class PublisherCreateRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? ContactEmail { get; set; }
}
