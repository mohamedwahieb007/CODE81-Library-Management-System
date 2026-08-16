using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Application.DTOs.Borrowing;

public class ReturnRequest
{
    [StringLength(1000)]
    public string? Notes { get; set; }
}
