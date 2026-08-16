# CODE81 Library Management System

A .NET 8 REST API for managing library catalog data, members, borrowing transactions, and system users with role-based access control.

## Architecture

Clean Architecture with four projects:

```
API → Application + Infrastructure
Infrastructure → Application → Domain
```

**Request flow:** Controller → Service → Repository → EF Core (`ApplicationDbContext`)

**Patterns:** `ServiceResult<T>`, `ApiResponse`, manual DTO mapping, Data Annotations validation, ASP.NET Core Identity + JWT Bearer authentication.

Repositories stage changes; the scoped `ApplicationDbContext` is the unit-of-work boundary and owns `SaveChangesAsync`.

## Technology Stack

- .NET 8 (SDK pinned in `global.json`)
- ASP.NET Core Web API
- Entity Framework Core 8 + SQL Server
- ASP.NET Core Identity (password hashing, roles)
- JWT Bearer authentication
- Swagger / OpenAPI
- xUnit + Moq for unit tests

## Prerequisites

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB, Express, or full instance)
- (Optional) Postman for API testing

## Setup

### 1. Create local configuration

Copy the example configuration file and edit it:

```bash
cp src/LibraryManagement.API/appsettings.Development.json.example \
   src/LibraryManagement.API/appsettings.Development.json
```

Open `appsettings.Development.json` and make the following changes:

**Connection string** — set `ConnectionStrings:DefaultConnection` to match your SQL Server instance:

| SQL Server type | Example connection string |
|-----------------|--------------------------|
| LocalDB | `Server=(localdb)\mssqllocaldb;Database=LibraryManagementDb;Trusted_Connection=True;TrustServerCertificate=True;` |
| SQL Server Express | `Server=.\SQLEXPRESS;Database=LibraryManagementDb;Trusted_Connection=True;TrustServerCertificate=True;` |
| Default instance on localhost | `Server=localhost;Database=LibraryManagementDb;Trusted_Connection=True;TrustServerCertificate=True;` |

**JWT key** — replace the placeholder with any random string of at least 32 characters:

```json
"Jwt": {
  "Key": "MyVerySecretKeyThatIsAtLeast32CharsLong!"
}
```

> **Important:** The application will refuse to start if `Jwt:Key` is empty or fewer than 32 characters.
> It prints a clear error message directing you to this setup step.

The `Seed` section already contains demo credentials — no changes needed there.

### 2. Apply database migrations

```bash
dotnet ef database update \
  --project src/LibraryManagement.Infrastructure \
  --startup-project src/LibraryManagement.API
```

This creates the `LibraryManagementDb` database and applies the `InitialCreate` migration.

### 3. Run the API

```bash
dotnet run --project src/LibraryManagement.API --launch-profile http
```

Swagger UI: **http://localhost:5013/swagger**

## Running Tests

```bash
dotnet test
```

## Seeded Demo Users

On first startup the API seeds three roles and three demo users from the `Seed` section of your configuration:

| Role | Email | Password |
|------|-------|----------|
| Administrator | admin@library.local | Admin@12345 |
| Librarian | librarian@library.local | Librarian@12345 |
| Staff | staff@library.local | Staff@12345 |

Log in via `POST /api/auth/login` to obtain a JWT, then click **Authorize** in Swagger and enter `Bearer <token>`.

## Roles and Authorization

| Area | Administrator | Librarian | Staff |
|------|:---:|:---:|:---:|
| Catalog read (books, authors, publishers, categories) | ✓ | ✓ | ✓ |
| Catalog write | ✓ | ✓ | — |
| Members read/write | ✓ | ✓ | — |
| Borrow / Return | ✓ | ✓ | ✓ |
| Borrowing history — all records | ✓ | ✓ | — |
| Borrowing history — own processed records only | ✓ | ✓ | ✓ |
| Overdue list | ✓ | ✓ | — |
| System users management | ✓ | — | — |
| Activity logs | ✓ | — | — |

## API Overview

| Controller | Base route | Notes |
|------------|-----------|-------|
| Auth | `POST /api/auth/login`, `GET /api/auth/me` | |
| Users | `/api/users` | Administrator only |
| Authors | `/api/authors` | |
| Publishers | `/api/publishers` | |
| Categories | `/api/categories` | Includes `GET /api/categories/tree` |
| Books | `/api/books` | Supports search + pagination |
| Members | `/api/members` | |
| Borrowing | `/api/borrowing` | `POST .../borrow`, `POST .../{id}/return`, `GET .../overdue` |
| Activity logs | `/api/activity-logs` | Administrator only |

**Book search parameters:** `GET /api/books?search=&authorId=&categoryId=&status=&pageNumber=&pageSize=`

**Overdue:** `GET /api/borrowing/overdue` returns Active transactions where `DueDate < now`.
Filtering history by `status=3` (the `Overdue` enum value) returns no results — overdue status is dynamically calculated, never stored.

## Key Business Rules

- **ISBN** must be unique across all books (409 on duplicate).
- **Borrow:** book must be `Available`; member must be active; `DueDate` must be today or later.
- **Atomicity:** a single `SaveChangesAsync` commits the book-status update, the borrowing transaction, and the activity log together.
- **Return:** only Active transactions can be returned; book reverts to `Available`.
- **Delete guards:** Authors, Publishers, Categories, Books, and Members cannot be hard-deleted while referenced by borrowing transactions or child records (409).
- **Users:** soft-deactivated (`IsActive = false`); cannot deactivate yourself or the last active Administrator.

## Sample Data

`scripts/sample-data.sql` inserts sample categories, authors, publishers, one book ("1984"), and two members.

Run it **after** migrations in SQL Server Management Studio or `sqlcmd` against `LibraryManagementDb`.

> **Required for Postman borrowing test:** the Postman collection's Borrow request uses `bookId=1` and `memberId=1`, which correspond to the records created by this script.

## Postman Collection

Import `postman/LibraryManagement.postman_collection.json`.

The collection uses collection-level variables. Default `baseUrl` is `http://localhost:5013`.

**Execution order:**

1. **Auth → Login (Admin)** — sends credentials, automatically stores the JWT in `{{token}}`.
2. All subsequent requests use `Bearer {{token}}` automatically.
3. **Users → Create User** — automatically stores the new user's ID in `{{userId}}`.
4. **Borrowing → Borrow Book** — requires sample data (see above); automatically stores the transaction ID in `{{borrowingId}}`.
5. **Borrowing → Return Book** — uses the stored `{{borrowingId}}`.

To test a different role, run the Login request again with different credentials — `{{token}}` updates automatically.

## Database ERD

`docs/ERD.md` — entity relationship diagram with PNG image and Mermaid source (renders on GitHub).

## Deliverables

| Artifact | Location |
|----------|----------|
| ERD (diagram + image) | `docs/ERD.md`, `docs/ERD.png` |
| SQL sample data | `scripts/sample-data.sql` |
| Postman collection | `postman/LibraryManagement.postman_collection.json` |
| Unit tests | `tests/LibraryManagement.Tests/` |

## Design Notes

- **No MediatR / CQRS / AutoMapper** — keeps the scope pragmatic and the code traceable without ceremony.
- **`ApplicationDbContext` as unit of work** — the DI-scoped context owns `SaveChangesAsync`; a separate `IUnitOfWork` abstraction adds no value here.
- **Identity for users** — handles password hashing, lockout configuration, and role management without custom implementations.
- **Soft user deactivation** — preserves FK integrity for borrowing `ProcessedBy` references and audit history.
- **Activity logging** — `ActivityLogService` stages log entries in the same DbContext transaction as the triggering operation; they commit atomically.
