using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Borrowing;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class BorrowingServiceTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static BorrowingService CreateSut(
        Mock<IBorrowingRepository> borrowings,
        Mock<IBookRepository> books,
        Mock<IGenericRepository<Member>> members,
        Mock<IActivityLogService> activityLog,
        ApplicationDbContext context)
        => new(borrowings.Object, books.Object, members.Object, activityLog.Object, context);

    [Fact]
    public async Task BorrowAsync_Success_UpdatesBookStatusAndLogsActivityInSingleSave()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var contextMock = new Mock<ApplicationDbContext>(options);
        var saveCalls = 0;
        var logStaged = false;
        contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1)
            .Callback(() =>
            {
                Assert.True(logStaged);
                saveCalls++;
            });

        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var members = new Mock<IGenericRepository<Member>>();
        var activityLog = new Mock<IActivityLogService>();

        var book = new Book { Id = 1, Title = "Book", ISBN = "9781111111111", Status = BookStatus.Available, PublisherId = 1, CategoryId = 1 };
        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        borrowings.Setup(b => b.GetActiveByBookIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BorrowingTransaction?)null);
        members.Setup(m => m.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Member { Id = 1, FullName = "Member", Email = "m@x.com", IsActive = true, MembershipDate = DateTime.UtcNow });

        borrowings.Setup(b => b.AddAsync(It.IsAny<BorrowingTransaction>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<BorrowingTransaction, CancellationToken>((t, _) => t.Id = 10);
        books.Setup(b => b.Update(It.IsAny<Book>()));
        activityLog.Setup(a => a.StageLogAsync(
                "u1", "Staff User", ActivityActions.Borrow, EntityTypes.BorrowingTransaction,
                "1", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(() => logStaged = true);

        borrowings.Setup(b => b.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 10,
                BookId = 1,
                MemberId = 1,
                Book = book,
                Member = new Member { Id = 1, FullName = "Member" },
                ProcessedBy = new ApplicationUser { Id = "u1", FullName = "Staff User" },
                ProcessedByUserId = "u1",
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(14),
                Status = BorrowingStatus.Active,
                CreatedAt = DateTime.UtcNow
            });

        var sut = CreateSut(borrowings, books, members, activityLog, contextMock.Object);
        var result = await sut.BorrowAsync(new BorrowRequest
        {
            BookId = 1,
            MemberId = 1,
            DueDate = DateTime.UtcNow.AddDays(14)
        }, "u1", "Staff User");

        Assert.True(result.Success);
        Assert.Equal(BookStatus.Borrowed, book.Status);
        Assert.Equal(1, saveCalls);
        activityLog.Verify(a => a.StageLogAsync(
            "u1", "Staff User", ActivityActions.Borrow, EntityTypes.BorrowingTransaction,
            "1", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BorrowAsync_PersistsActivityLogWithBorrowInSingleSave()
    {
        await using var context = CreateContext();
        var activityLog = new ActivityLogService(context);

        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var members = new Mock<IGenericRepository<Member>>();

        var book = new Book { Id = 1, Status = BookStatus.Available, PublisherId = 1, CategoryId = 1 };
        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        borrowings.Setup(b => b.GetActiveByBookIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BorrowingTransaction?)null);
        members.Setup(m => m.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Member { Id = 1, IsActive = true, MembershipDate = DateTime.UtcNow });
        borrowings.Setup(b => b.AddAsync(It.IsAny<BorrowingTransaction>(), It.IsAny<CancellationToken>()))
            .Callback<BorrowingTransaction, CancellationToken>((t, _) =>
            {
                t.Id = 7;
                context.BorrowingTransactions.Add(t);
            })
            .Returns(Task.CompletedTask);
        borrowings.Setup(b => b.GetByIdWithDetailsAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 7,
                BookId = 1,
                MemberId = 1,
                ProcessedByUserId = "u1",
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(7),
                Status = BorrowingStatus.Active,
                CreatedAt = DateTime.UtcNow
            });

        var sut = new BorrowingService(borrowings.Object, books.Object, members.Object, activityLog, context);

        await sut.BorrowAsync(new BorrowRequest
        {
            BookId = 1,
            MemberId = 1,
            DueDate = DateTime.UtcNow.AddDays(7)
        }, "u1", "Staff");

        Assert.Single(await context.BorrowingTransactions.ToListAsync());
        var log = Assert.Single(await context.ActivityLogs.ToListAsync());
        Assert.Equal(ActivityActions.Borrow, log.Action);
        Assert.Equal("1", log.EntityId);
    }

    [Fact]
    public async Task ReturnAsync_SingleSave_StagesLogBeforeCommit()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var contextMock = new Mock<ApplicationDbContext>(options);
        var saveCalls = 0;
        var logStaged = false;
        contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1)
            .Callback(() =>
            {
                Assert.True(logStaged);
                saveCalls++;
            });

        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var activityLog = new Mock<IActivityLogService>();

        var book = new Book { Id = 1, Status = BookStatus.Borrowed, PublisherId = 1, CategoryId = 1 };
        var transaction = new BorrowingTransaction
        {
            Id = 5,
            BookId = 1,
            MemberId = 1,
            Status = BorrowingStatus.Active,
            ProcessedByUserId = "u1",
            BorrowDate = DateTime.UtcNow.AddDays(-7),
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        borrowings.Setup(b => b.GetByIdForUpdateAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(transaction);
        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        borrowings.Setup(b => b.Update(It.IsAny<BorrowingTransaction>()));
        books.Setup(b => b.Update(It.IsAny<Book>()));
        activityLog.Setup(a => a.StageLogAsync(
                "u2", "Return Staff", ActivityActions.Return, EntityTypes.BorrowingTransaction,
                "5", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(() => logStaged = true);

        borrowings.Setup(b => b.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction { Id = 5, Status = BorrowingStatus.Returned, BookId = 1, MemberId = 1, ProcessedByUserId = "u1", BorrowDate = DateTime.UtcNow, DueDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });

        var sut = CreateSut(borrowings, books, new Mock<IGenericRepository<Member>>(), activityLog, contextMock.Object);
        var result = await sut.ReturnAsync(5, new ReturnRequest(), "u2", "Return Staff");

        Assert.True(result.Success);
        Assert.Equal(1, saveCalls);
    }

    [Fact]
    public async Task BorrowAsync_MissingBook_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        books.Setup(b => b.GetByIdForUpdateAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Book?)null);

        var sut = CreateSut(borrowings, books, new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.BorrowAsync(new BorrowRequest { BookId = 99, MemberId = 1, DueDate = DateTime.UtcNow.AddDays(7) }, "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task BorrowAsync_MissingMember_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var members = new Mock<IGenericRepository<Member>>();

        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 1, Status = BookStatus.Available, PublisherId = 1, CategoryId = 1 });
        borrowings.Setup(b => b.GetActiveByBookIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BorrowingTransaction?)null);
        members.Setup(m => m.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Member?)null);

        var sut = CreateSut(borrowings, books, members, new Mock<IActivityLogService>(), context);
        var result = await sut.BorrowAsync(new BorrowRequest { BookId = 1, MemberId = 99, DueDate = DateTime.UtcNow.AddDays(7) }, "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task BorrowAsync_UnavailableBook_ReturnsConflict()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();

        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 1, Status = BookStatus.Borrowed, PublisherId = 1, CategoryId = 1 });

        var sut = CreateSut(borrowings, books, new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.BorrowAsync(new BorrowRequest { BookId = 1, MemberId = 1, DueDate = DateTime.UtcNow.AddDays(7) }, "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task BorrowAsync_DuplicateActiveBorrow_ReturnsConflict()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();

        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 1, Status = BookStatus.Available, PublisherId = 1, CategoryId = 1 });
        borrowings.Setup(b => b.GetActiveByBookIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 99,
                BookId = 1,
                MemberId = 2,
                Status = BorrowingStatus.Active,
                ProcessedByUserId = "other-user",
                BorrowDate = DateTime.UtcNow.AddDays(-7),
                DueDate = DateTime.UtcNow.AddDays(7)
            });

        var sut = CreateSut(borrowings, books, new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.BorrowAsync(new BorrowRequest { BookId = 1, MemberId = 1, DueDate = DateTime.UtcNow.AddDays(7) }, "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
        Assert.Contains("active borrowing", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BorrowAsync_InactiveMember_ReturnsConflict()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var members = new Mock<IGenericRepository<Member>>();

        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 1, Status = BookStatus.Available, PublisherId = 1, CategoryId = 1 });
        borrowings.Setup(b => b.GetActiveByBookIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BorrowingTransaction?)null);
        members.Setup(m => m.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Member { Id = 1, IsActive = false, MembershipDate = DateTime.UtcNow });

        var sut = CreateSut(borrowings, books, members, new Mock<IActivityLogService>(), context);
        var result = await sut.BorrowAsync(new BorrowRequest { BookId = 1, MemberId = 1, DueDate = DateTime.UtcNow.AddDays(7) }, "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task ReturnAsync_Success_UpdatesBookStatusAndLogsActivity()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        var books = new Mock<IBookRepository>();
        var activityLog = new Mock<IActivityLogService>();

        var book = new Book { Id = 1, Status = BookStatus.Borrowed, PublisherId = 1, CategoryId = 1 };
        var transaction = new BorrowingTransaction
        {
            Id = 5,
            BookId = 1,
            MemberId = 1,
            Status = BorrowingStatus.Active,
            ProcessedByUserId = "u1",
            BorrowDate = DateTime.UtcNow.AddDays(-7),
            DueDate = DateTime.UtcNow.AddDays(7),
            Book = book
        };

        borrowings.Setup(b => b.GetByIdForUpdateAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(transaction);
        books.Setup(b => b.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        borrowings.Setup(b => b.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 5,
                BookId = 1,
                MemberId = 1,
                Status = BorrowingStatus.Returned,
                ReturnDate = DateTime.UtcNow,
                Book = book,
                Member = new Member { Id = 1, FullName = "Member" },
                ProcessedBy = new ApplicationUser { FullName = "Staff" },
                ProcessedByUserId = "u1",
                BorrowDate = DateTime.UtcNow.AddDays(-7),
                DueDate = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow
            });

        var sut = CreateSut(borrowings, books, new Mock<IGenericRepository<Member>>(), activityLog, context);
        var result = await sut.ReturnAsync(5, new ReturnRequest(), "u2", "Return Staff");

        Assert.True(result.Success);
        Assert.Equal(BorrowingStatus.Returned, transaction.Status);
        Assert.Equal(BookStatus.Available, book.Status);
        activityLog.Verify(a => a.StageLogAsync(
            "u2", "Return Staff", ActivityActions.Return, EntityTypes.BorrowingTransaction,
            "5", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReturnAsync_MissingTransaction_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        borrowings.Setup(b => b.GetByIdForUpdateAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((BorrowingTransaction?)null);

        var sut = CreateSut(borrowings, new Mock<IBookRepository>(), new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.ReturnAsync(99, new ReturnRequest(), "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task ReturnAsync_DoubleReturn_ReturnsConflict()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        borrowings.Setup(b => b.GetByIdForUpdateAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 5,
                Status = BorrowingStatus.Returned,
                BookId = 1,
                MemberId = 1,
                ProcessedByUserId = "u1",
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow
            });

        var sut = CreateSut(borrowings, new Mock<IBookRepository>(), new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.ReturnAsync(5, new ReturnRequest(), "u1", "User");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task GetHistoryAsync_ScopesToProcessedByUserWhenRestricted()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        string? capturedUserId = null;

        borrowings.Setup(b => b.GetPagedWithDetailsAsync(1, 10, null, null, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback<int, int, BorrowingStatus?, int?, int?, string?, CancellationToken>((_, _, _, _, _, userId, _) => capturedUserId = userId)
            .ReturnsAsync(new PagedResult<BorrowingTransaction> { Items = [], PageNumber = 1, PageSize = 10, TotalRecords = 0 });

        var sut = CreateSut(borrowings, new Mock<IBookRepository>(), new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        await sut.GetHistoryAsync(1, 10, restrictToProcessedByUserId: "staff-user-1");

        Assert.Equal("staff-user-1", capturedUserId);
    }

    [Fact]
    public async Task GetByIdAsync_OtherUsersRecord_ReturnsForbidden()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        borrowings.Setup(b => b.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BorrowingTransaction
            {
                Id = 1,
                BookId = 1,
                MemberId = 1,
                ProcessedByUserId = "other-user",
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });

        var sut = CreateSut(borrowings, new Mock<IBookRepository>(), new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.GetByIdAsync(1, restrictToProcessedByUserId: "staff-user-1");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, result.StatusCode);
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsPaginationMetadata()
    {
        await using var context = CreateContext();
        var borrowings = new Mock<IBorrowingRepository>();
        borrowings.Setup(b => b.GetPagedWithDetailsAsync(1, 10, null, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BorrowingTransaction>
            {
                Items = [new BorrowingTransaction { Id = 1, BookId = 1, MemberId = 1, ProcessedByUserId = "u1", BorrowDate = DateTime.UtcNow, DueDate = DateTime.UtcNow }],
                PageNumber = 1,
                PageSize = 10,
                TotalRecords = 25
            });

        var sut = CreateSut(borrowings, new Mock<IBookRepository>(), new Mock<IGenericRepository<Member>>(), new Mock<IActivityLogService>(), context);
        var result = await sut.GetHistoryAsync(1, 10);

        Assert.True(result.Success);
        Assert.Equal(25, result.Data!.TotalRecords);
        Assert.Equal(3, result.Data.TotalPages);
    }
}
