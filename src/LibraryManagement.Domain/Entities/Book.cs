using LibraryManagement.Domain.Common;
using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Domain.Entities;

public class Book : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public string? Edition { get; set; }
    public string? Language { get; set; }
    public int? PublicationYear { get; set; }
    public string? Summary { get; set; }
    public string? CoverImageUrl { get; set; }
    public BookStatus Status { get; set; } = BookStatus.Available;

    public int PublisherId { get; set; }
    public Publisher Publisher { get; set; } = null!;

    /// <summary>
    /// Primary classification. Hierarchy is modelled on Category itself.
    /// </summary>
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public ICollection<Author> Authors { get; set; } = new List<Author>();
    public ICollection<BorrowingTransaction> BorrowingTransactions { get; set; } = new List<BorrowingTransaction>();
}
