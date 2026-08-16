-- CODE81 Library Management System — Sample Reference Data
-- Prerequisites:
--   1. Database created and EF migration `InitialCreate` applied
--   2. Identity roles/users seeded via application startup (AdminUserSeeder)
-- This script inserts catalog and member sample data only.
-- It does NOT insert Identity users or password hashes.

SET NOCOUNT ON;

BEGIN TRANSACTION;

-- Categories (hierarchical)
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Fiction')
BEGIN
    INSERT INTO Categories (Name, Description, ParentCategoryId, CreatedAt, UpdatedAt)
    VALUES (N'Fiction', N'Fictional works', NULL, SYSUTCDATETIME(), NULL);

    DECLARE @FictionId INT = SCOPE_IDENTITY();

    INSERT INTO Categories (Name, Description, ParentCategoryId, CreatedAt, UpdatedAt)
    VALUES (N'Science Fiction', N'Sci-fi subgenre', @FictionId, SYSUTCDATETIME(), NULL);

    INSERT INTO Categories (Name, Description, ParentCategoryId, CreatedAt, UpdatedAt)
    VALUES (N'Non-Fiction', N'Non-fictional works', NULL, SYSUTCDATETIME(), NULL);
END

-- Authors
IF NOT EXISTS (SELECT 1 FROM Authors WHERE LastName = N'Orwell')
BEGIN
    INSERT INTO Authors (FirstName, LastName, Biography, CreatedAt, UpdatedAt)
    VALUES
        (N'George', N'Orwell', N'English novelist and essayist.', SYSUTCDATETIME(), NULL),
        (N'Isaac', N'Asimov', N'American writer and professor of biochemistry.', SYSUTCDATETIME(), NULL);
END

-- Publishers
IF NOT EXISTS (SELECT 1 FROM Publishers WHERE Name = N'Penguin Books')
BEGIN
    INSERT INTO Publishers (Name, Address, ContactEmail, CreatedAt, UpdatedAt)
    VALUES
        (N'Penguin Books', N'London, UK', N'contact@penguin.example', SYSUTCDATETIME(), NULL),
        (N'Gollancz', N'London, UK', N'info@gollancz.example', SYSUTCDATETIME(), NULL);
END

-- Members
IF NOT EXISTS (SELECT 1 FROM Members WHERE Email = N'alice.reader@example.com')
BEGIN
    INSERT INTO Members (FullName, Email, PhoneNumber, Address, MembershipDate, IsActive, CreatedAt, UpdatedAt)
    VALUES
        (N'Alice Reader', N'alice.reader@example.com', N'555-0101', N'10 Library Lane', SYSUTCDATETIME(), 1, SYSUTCDATETIME(), NULL),
        (N'Bob Borrower', N'bob.borrower@example.com', N'555-0102', N'22 Book Street', SYSUTCDATETIME(), 1, SYSUTCDATETIME(), NULL);
END

-- Sample book (requires category, publisher, author IDs)
DECLARE @CategoryId INT = (SELECT TOP 1 Id FROM Categories WHERE Name = N'Fiction' ORDER BY Id);
DECLARE @PublisherId INT = (SELECT TOP 1 Id FROM Publishers WHERE Name = N'Penguin Books' ORDER BY Id);
DECLARE @AuthorId INT = (SELECT TOP 1 Id FROM Authors WHERE LastName = N'Orwell' ORDER BY Id);

IF @CategoryId IS NOT NULL AND @PublisherId IS NOT NULL AND @AuthorId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Books WHERE ISBN = N'9780451524935')
BEGIN
    INSERT INTO Books (Title, ISBN, Edition, Language, PublicationYear, Summary, CoverImageUrl, Status, PublisherId, CategoryId, CreatedAt, UpdatedAt)
    VALUES (
        N'1984',
        N'9780451524935',
        N'Signet Classic',
        N'English',
        1950,
        N'Dystopian social science fiction novel.',
        NULL,
        1, -- Available
        @PublisherId,
        @CategoryId,
        SYSUTCDATETIME(),
        NULL
    );

    DECLARE @BookId INT = SCOPE_IDENTITY();

    INSERT INTO BookAuthors (BookId, AuthorId)
    VALUES (@BookId, @AuthorId);
END

COMMIT TRANSACTION;

PRINT 'Sample data script completed.';
