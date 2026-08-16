using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Books;

public class BookCreateRequest
{
    [Required]
    [StringLength(300, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 1)]
    public string ISBN { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Edition { get; set; }

    [StringLength(50)]
    public string? Language { get; set; }

    [Range(1000, 9999)]
    public int? PublicationYear { get; set; }

    [StringLength(4000)]
    public string? Summary { get; set; }

    [StringLength(1000)]
    public string? CoverImageUrl { get; set; }

    [Required]
    public int PublisherId { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [Required]
    [MinLength(1)]
    public List<int> AuthorIds { get; set; } = [];
}
