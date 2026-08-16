namespace LibraryManagement.Domain.Constants;

public static class ActivityActions
{
    public const string Borrow = "Borrow";
    public const string Return = "Return";
    public const string UserCreated = "UserCreated";
    public const string UserDeactivated = "UserDeactivated";
    public const string RoleChanged = "RoleChanged";
}

public static class EntityTypes
{
    public const string BorrowingTransaction = "BorrowingTransaction";
    public const string Book = "Book";
    public const string Member = "Member";
    public const string User = "User";
}
