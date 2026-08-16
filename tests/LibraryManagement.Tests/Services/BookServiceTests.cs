using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Books;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Domain.Enums;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class BookServiceTests
{
    private static BookCreateRequest ValidCreateRequest() => new()
    {
        Title = "Test Book",
        ISBN = "9780000000001",
        Language = "English",
        Summary = "A summary",
        PublisherId = 1,
        CategoryId = 1,
        AuthorIds = [1, 2]
    };

    private static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Publishers.Add(new Publisher { Id = 1, Name = "Test Publisher" });
        context.Categories.Add(new Category { Id = 1, Name = "Fiction" });
        context.Authors.AddRange(
            new Author { Id = 1, FirstName = "Jane", LastName = "Austen" },
            new Author { Id = 2, FirstName = "Charlotte", LastName = "Bronte" });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task CreateAsync_ValidBook_Succeeds()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIsbnAsync("9780000000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        repo.Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<Book, CancellationToken>((b, _) => b.Id = 10);
        repo.Setup(r => r.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book
            {
                Id = 10,
                Title = "Test Book",
                ISBN = "9780000000001",
                Language = "English",
                Summary = "A summary",
                Status = BookStatus.Available,
                PublisherId = 1,
                Publisher = new Publisher { Id = 1, Name = "Test Publisher" },
                CategoryId = 1,
                Category = new Category { Id = 1, Name = "Fiction" },
                Authors =
                [
                    new Author { Id = 1, FirstName = "Jane", LastName = "Austen" },
                    new Author { Id = 2, FirstName = "Charlotte", LastName = "Bronte" }
                ],
                CreatedAt = DateTime.UtcNow
            });

        var sut = new BookService(repo.Object, context);
        var result = await sut.CreateAsync(ValidCreateRequest());

        Assert.True(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Created, result.StatusCode);
        Assert.Equal("Test Book", result.Data!.Title);
        Assert.Equal(BookStatus.Available, result.Data.Status);
        Assert.Equal(2, result.Data.Authors.Count);
    }

    [Fact]
    public async Task CreateAsync_MissingPublisher_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIsbnAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var request = ValidCreateRequest();
        request.PublisherId = 999;

        var sut = new BookService(repo.Object, context);
        var result = await sut.CreateAsync(request);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
        Assert.Contains("Publisher", result.Message);
    }

    [Fact]
    public async Task CreateAsync_MissingCategory_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIsbnAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var request = ValidCreateRequest();
        request.CategoryId = 999;

        var sut = new BookService(repo.Object, context);
        var result = await sut.CreateAsync(request);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
        Assert.Contains("Category", result.Message);
    }

    [Fact]
    public async Task CreateAsync_MissingAuthor_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIsbnAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var request = ValidCreateRequest();
        request.AuthorIds = [1, 999];

        var sut = new BookService(repo.Object, context);
        var result = await sut.CreateAsync(request);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
        Assert.Contains("author", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAsync_DuplicateIsbn_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIsbnAsync("9780000000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 5, ISBN = "9780000000001" });

        var sut = new BookService(repo.Object, context);
        var result = await sut.CreateAsync(ValidCreateRequest());

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_MissingBook_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdForUpdateAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var sut = new BookService(repo.Object, context);
        var result = await sut.UpdateAsync(99, new BookUpdateRequest
        {
            Title = "Updated",
            ISBN = "9780000000002",
            PublisherId = 1,
            CategoryId = 1,
            AuthorIds = [1]
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_InvalidPublisher_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var book = new Book
        {
            Id = 1,
            Title = "Original",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1,
            Authors = [new Author { Id = 1, FirstName = "Jane", LastName = "Austen" }]
        };

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        repo.Setup(r => r.GetByIsbnAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var sut = new BookService(repo.Object, context);
        var result = await sut.UpdateAsync(1, new BookUpdateRequest
        {
            Title = "Updated",
            ISBN = "9780000000001",
            PublisherId = 999,
            CategoryId = 1,
            AuthorIds = [1]
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_IsbnConflict_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        var book = new Book
        {
            Id = 1,
            Title = "Original",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1,
            Authors = [new Author { Id = 1, FirstName = "Jane", LastName = "Austen" }]
        };

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        repo.Setup(r => r.GetByIsbnAsync("9780000000009", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book { Id = 2, ISBN = "9780000000009" });

        var sut = new BookService(repo.Object, context);
        var result = await sut.UpdateAsync(1, new BookUpdateRequest
        {
            Title = "Updated",
            ISBN = "9780000000009",
            PublisherId = 1,
            CategoryId = 1,
            AuthorIds = [1]
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesAuthors()
    {
        await using var context = CreateInMemoryContext();
        var author1 = new Author { Id = 1, FirstName = "Jane", LastName = "Austen" };
        var author2 = new Author { Id = 2, FirstName = "Charlotte", LastName = "Bronte" };
        var book = new Book
        {
            Id = 1,
            Title = "Original",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1,
            Authors = [author1]
        };

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        repo.Setup(r => r.GetByIsbnAsync("9780000000001", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        repo.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Book
            {
                Id = 1,
                Title = "Updated Title",
                ISBN = "9780000000001",
                PublisherId = 1,
                Publisher = new Publisher { Id = 1, Name = "Test Publisher" },
                CategoryId = 1,
                Category = new Category { Id = 1, Name = "Fiction" },
                Authors = [author2],
                Status = BookStatus.Available,
                CreatedAt = DateTime.UtcNow
            });

        var sut = new BookService(repo.Object, context);
        var result = await sut.UpdateAsync(1, new BookUpdateRequest
        {
            Title = "Updated Title",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1,
            AuthorIds = [2]
        });

        Assert.True(result.Success);
        Assert.Single(book.Authors);
        Assert.Equal(2, book.Authors.First().Id);
        Assert.Equal("Updated Title", result.Data!.Title);
        Assert.Single(result.Data.Authors);
        Assert.Equal(2, result.Data.Authors[0].Id);
    }

    [Fact]
    public async Task SearchAsync_ReturnsPaginationMetadata()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.SearchPagedAsync(It.IsAny<BookSearchCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Book>
            {
                Items = [new Book { Id = 1, Title = "Alpha", ISBN = "9780000000001" }],
                PageNumber = 2,
                PageSize = 5,
                TotalRecords = 11
            });

        var sut = new BookService(repo.Object, context);
        var result = await sut.SearchAsync(new BookSearchCriteria { PageNumber = 2, PageSize = 5 });

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.PageNumber);
        Assert.Equal(5, result.Data.PageSize);
        Assert.Equal(11, result.Data.TotalRecords);
        Assert.Equal(3, result.Data.TotalPages);
        Assert.Single(result.Data.Items);
    }

    [Fact]
    public async Task SearchAsync_PassesCriteriaToRepository()
    {
        await using var context = CreateInMemoryContext();
        BookSearchCriteria? captured = null;

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.SearchPagedAsync(It.IsAny<BookSearchCriteria>(), It.IsAny<CancellationToken>()))
            .Callback<BookSearchCriteria, CancellationToken>((c, _) => captured = c)
            .ReturnsAsync(new PagedResult<Book> { Items = [], PageNumber = 1, PageSize = 10, TotalRecords = 0 });

        var sut = new BookService(repo.Object, context);
        await sut.SearchAsync(new BookSearchCriteria
        {
            Search = "gatsby",
            AuthorId = 3,
            PublisherId = 1,
            CategoryId = 2,
            Language = "English",
            Status = BookStatus.Available,
            PageNumber = 1,
            PageSize = 10
        });

        Assert.NotNull(captured);
        Assert.Equal("gatsby", captured!.Search);
        Assert.Equal(3, captured.AuthorId);
        Assert.Equal(1, captured.PublisherId);
        Assert.Equal(2, captured.CategoryId);
        Assert.Equal("English", captured.Language);
        Assert.Equal(BookStatus.Available, captured.Status);
    }

    [Fact]
    public async Task DeleteAsync_MissingBook_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var sut = new BookService(repo.Object, context);
        var result = await sut.DeleteAsync(99);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_SafeDelete_Succeeds()
    {
        await using var context = CreateInMemoryContext();
        var book = new Book
        {
            Id = 1,
            Title = "To Delete",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1,
            Publisher = new Publisher { Id = 1, Name = "Test Publisher" },
            Category = new Category { Id = 1, Name = "Fiction" },
            Authors = [],
            Status = BookStatus.Available,
            CreatedAt = DateTime.UtcNow
        };

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        repo.Setup(r => r.HasBorrowingTransactionsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repo.Setup(r => r.GetByIdForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);

        var sut = new BookService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.True(result.Success);
        repo.Verify(r => r.Remove(book), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_HasBorrowingTransactions_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        var book = new Book
        {
            Id = 1,
            Title = "Borrowed Book",
            ISBN = "9780000000001",
            PublisherId = 1,
            CategoryId = 1
        };

        var repo = new Mock<IBookRepository>();
        repo.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        repo.Setup(r => r.HasBorrowingTransactionsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var sut = new BookService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }
}
