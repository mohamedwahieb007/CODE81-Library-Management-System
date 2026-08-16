namespace LibraryManagement.Domain.Constants;

public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string Librarian = "Librarian";
    public const string Staff = "Staff";

    public static readonly string[] All =
    [
        Administrator,
        Librarian,
        Staff
    ];

    public const string CatalogRead = $"{Administrator},{Librarian},{Staff}";
    public const string CatalogWrite = $"{Administrator},{Librarian}";

    public const string MemberRead = $"{Administrator},{Librarian}";
    public const string MemberWrite = $"{Administrator},{Librarian}";

    /// <summary>Desk staff may process borrow/return transactions.</summary>
    public const string BorrowingWrite = $"{Administrator},{Librarian},{Staff}";

    /// <summary>Full borrowing history for administrators and librarians.</summary>
    public const string BorrowingRead = $"{Administrator},{Librarian}";

    /// <summary>System user management — administrator only.</summary>
    public const string UserManagement = Administrator;
}
