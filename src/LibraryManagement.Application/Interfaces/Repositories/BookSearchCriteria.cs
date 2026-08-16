using LibraryManagement.Domain.Enums;

namespace LibraryManagement.Application.Interfaces.Repositories;

public class BookSearchCriteria
{
    public string? Search { get; set; }
    public int? AuthorId { get; set; }
    public int? PublisherId { get; set; }
    public int? CategoryId { get; set; }
    public string? Language { get; set; }
    public BookStatus? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
