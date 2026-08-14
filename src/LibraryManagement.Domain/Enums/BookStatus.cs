namespace LibraryManagement.Domain.Enums;

/// <summary>
/// Represents whether a book is currently available for borrowing (In) or checked out (Out).
/// </summary>
public enum BookStatus
{
    Available = 1,
    Borrowed = 2
}
