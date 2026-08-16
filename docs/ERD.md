# Entity Relationship Diagram

![ERD](ERD.png)

## Overview

The Library Management System uses SQL Server with ASP.NET Core Identity tables and domain tables for catalog, members, borrowing, and audit logging.

```mermaid
erDiagram
    ApplicationUser ||--o{ BorrowingTransaction : "ProcessedBy"
    ApplicationUser ||--o{ ActivityLog : "optional UserId"

    Author }o--o{ Book : "BookAuthors"
    Publisher ||--o{ Book : "PublisherId"
    Category ||--o{ Book : "CategoryId"
    Category ||--o{ Category : "ParentCategoryId"

    Book ||--o{ BorrowingTransaction : "BookId"
    Member ||--o{ BorrowingTransaction : "MemberId"

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        bool IsActive
        datetime CreatedAt
    }

    Author {
        int Id PK
        string FirstName
        string LastName
        string Biography
    }

    Publisher {
        int Id PK
        string Name
        string Address
        string ContactEmail
    }

    Category {
        int Id PK
        string Name
        string Description
        int ParentCategoryId FK
    }

    Book {
        int Id PK
        string Title
        string ISBN UK
        string Edition
        string Language
        int PublicationYear
        string Summary
        string CoverImageUrl
        int Status
        int PublisherId FK
        int CategoryId FK
    }

    Member {
        int Id PK
        string FullName
        string Email UK
        string PhoneNumber
        string Address
        datetime MembershipDate
        bool IsActive
    }

    BorrowingTransaction {
        int Id PK
        int BookId FK
        int MemberId FK
        string ProcessedByUserId FK
        datetime BorrowDate
        datetime DueDate
        datetime ReturnDate
        int Status
        string Notes
    }

    ActivityLog {
        int Id PK
        string UserId FK
        string UserName
        string Action
        string EntityType
        string EntityId
        string Details
        datetime Timestamp
    }

    BookAuthors {
        int BookId PK_FK
        int AuthorId PK_FK
    }
```

## Key Relationships

| Relationship | Cardinality | Delete behavior |
|--------------|-------------|-----------------|
| Book → Publisher | N:1 | Restrict |
| Book → Category | N:1 | Restrict |
| Book ↔ Author | M:N via BookAuthors | Restrict on Author side |
| BorrowingTransaction → Book/Member/User | N:1 | Restrict |
| ActivityLog → User | N:1 optional | SetNull |

## Indexes (selected)

- `Books.ISBN` — unique
- `Members.Email` — unique
- `BorrowingTransactions (BookId, Status)` — active loan lookup
- `ActivityLogs.Timestamp` — audit queries

## Enums

| Enum | Values |
|------|--------|
| BookStatus | Available (1), Borrowed (2) |
| BorrowingStatus | Active (1), Returned (2), Overdue (3). Overdue loans are queried from Active rows past DueDate via `GET /api/borrowing/overdue`; the Overdue enum value is reserved and not persisted on write. |

## Identity Tables

Standard ASP.NET Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, etc.) store system users and role assignments. Passwords are hashed by Identity — never inserted via SQL scripts.
