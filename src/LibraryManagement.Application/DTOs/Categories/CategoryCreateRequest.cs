using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Categories;

public class CategoryCreateRequest
{
    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public int? ParentCategoryId { get; set; }
}
