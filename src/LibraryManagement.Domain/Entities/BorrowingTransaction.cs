using LibraryManagement.Domain.Common;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Domain.Entities;

public class BorrowingTransaction : BaseEntity
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    /// <summary>
    /// The system user (staff/librarian/admin) who processed this borrow or return.
    /// </summary>
    public string ProcessedByUserId { get; set; } = string.Empty;
    public ApplicationUser ProcessedBy { get; set; } = null!;

    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public BorrowingStatus Status { get; set; } = BorrowingStatus.Active;
    public string? Notes { get; set; }
}
