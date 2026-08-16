using LibraryManagement.Application.DTOs.Authors;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class AuthorAndPublisherServiceTests
{
    [Fact]
    public async Task AuthorGetById_Missing_ReturnsNotFound()
    {
        var repo = new Mock<IGenericRepository<Author>>();
        repo.Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Author?)null);

        var sut = new AuthorService(repo.Object, CreateContextMock());
        var result = await sut.GetByIdAsync(42);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task AuthorCreate_TrimsName()
    {
        var repo = new Mock<IGenericRepository<Author>>();
        repo.Setup(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<Author, CancellationToken>((a, _) => a.Id = 1);

        var sut = new AuthorService(repo.Object, CreateContextMock());
        var result = await sut.CreateAsync(new AuthorCreateRequest
        {
            FirstName = "  Jane  ",
            LastName = "  Austen "
        });

        Assert.True(result.Success);
        Assert.Equal("Jane", result.Data!.FirstName);
        Assert.Equal("Austen", result.Data.LastName);
    }

    [Fact]
    public async Task PublisherGetById_Missing_ReturnsNotFound()
    {
        var repo = new Mock<IGenericRepository<Publisher>>();
        repo.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Publisher?)null);

        var sut = new PublisherService(repo.Object, CreateContextMock());
        var result = await sut.GetByIdAsync(7);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task AuthorDeleteAsync_HasReferencedBooks_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        var author = new Author { Id = 1, FirstName = "Jane", LastName = "Austen" };
        context.Authors.Add(author);
        context.Publishers.Add(new Publisher { Id = 1, Name = "Test Publisher" });
        context.Categories.Add(new Category { Id = 1, Name = "Fiction" });
        context.Books.Add(new Book
        {
            Id = 1,
            Title = "Referenced Book",
            ISBN = "9781111111111",
            PublisherId = 1,
            CategoryId = 1,
            Authors = [author]
        });
        await context.SaveChangesAsync();

        var repo = new Mock<IGenericRepository<Author>>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Author { Id = 1, FirstName = "Jane", LastName = "Austen" });

        var sut = new AuthorService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
        Assert.Contains("books", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PublisherDeleteAsync_HasReferencedBooks_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        context.Publishers.Add(new Publisher { Id = 1, Name = "Test Publisher" });
        context.Categories.Add(new Category { Id = 1, Name = "Fiction" });
        context.Books.Add(new Book
        {
            Id = 1,
            Title = "Referenced Book",
            ISBN = "9781111111111",
            PublisherId = 1,
            CategoryId = 1
        });
        await context.SaveChangesAsync();

        var repo = new Mock<IGenericRepository<Publisher>>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Publisher { Id = 1, Name = "Test Publisher" });

        var sut = new PublisherService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
        Assert.Contains("books", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ApplicationDbContext CreateContextMock()
    {
        var mock = new Mock<ApplicationDbContext>(
            new DbContextOptionsBuilder<ApplicationDbContext>().Options);
        mock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return mock.Object;
    }
}
