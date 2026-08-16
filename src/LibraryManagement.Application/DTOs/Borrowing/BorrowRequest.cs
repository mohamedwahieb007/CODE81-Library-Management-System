using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Borrowing;

public class BorrowRequest
{
    [Required]
    public int BookId { get; set; }

    [Required]
    public int MemberId { get; set; }

    [Required]
    public DateTime DueDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}
