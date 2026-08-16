using LibraryManagement.Application.DTOs.Categories;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class CategoryServiceTests
{
    [Fact]
    public async Task CreateAsync_RootCategory_Succeeds()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.NameExistsAsync("Fiction", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        repo.Setup(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<Category, CancellationToken>((c, _) => c.Id = 1);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.CreateAsync(new CategoryCreateRequest { Name = "Fiction" });

        Assert.True(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Created, result.StatusCode);
        Assert.Equal("Fiction", result.Data!.Name);
        Assert.Null(result.Data.ParentCategoryId);
    }

    [Fact]
    public async Task CreateAsync_ChildCategory_Succeeds()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repo.Setup(r => r.NameExistsAsync("Science Fiction", 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        repo.Setup(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.CreateAsync(new CategoryCreateRequest
        {
            Name = "Science Fiction",
            ParentCategoryId = 1
        });

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.ParentCategoryId);
    }

    [Fact]
    public async Task CreateAsync_MissingParent_ReturnsNotFound()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.ExistsAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.CreateAsync(new CategoryCreateRequest
        {
            Name = "Orphan",
            ParentCategoryId = 999
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_SelfAsParent_ReturnsConflict()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { Id = 1, Name = "Fiction" });
        repo.Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repo.Setup(r => r.WouldCreateCycleAsync(1, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.UpdateAsync(1, new CategoryUpdateRequest
        {
            Name = "Fiction",
            ParentCategoryId = 1
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_DescendantAsParent_ReturnsConflict()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { Id = 1, Name = "A" });
        repo.Setup(r => r.ExistsAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repo.Setup(r => r.WouldCreateCycleAsync(1, 3, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.UpdateAsync(1, new CategoryUpdateRequest
        {
            Name = "A",
            ParentCategoryId = 3
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameUnderSameParent_ReturnsConflict()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.NameExistsAsync("Fiction", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = new CategoryService(repo.Object, CreateContextMock());

        var result = await sut.CreateAsync(new CategoryCreateRequest { Name = "Fiction" });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task GetTreeAsync_BuildsHierarchy()
    {
        var repo = new Mock<ICategoryRepository>();
        repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new Category { Id = 1, Name = "Fiction" },
            new Category { Id = 2, Name = "Science Fiction", ParentCategoryId = 1 },
            new Category { Id = 3, Name = "Non-Fiction" }
        ]);

        var sut = new CategoryService(repo.Object, CreateContextMock());
        var tree = await sut.GetTreeAsync();

        Assert.True(tree.Success);
        Assert.Equal(2, tree.Data!.Count);
        var fiction = tree.Data.Single(n => n.Name == "Fiction");
        Assert.Single(fiction.Children);
        Assert.Equal("Science Fiction", fiction.Children[0].Name);
    }

    [Fact]
    public void BuildTree_PlacesOrphansAtRoot()
    {
        var categories = new List<Category>
        {
            new() { Id = 2, Name = "Child", ParentCategoryId = 99 },
            new() { Id = 1, Name = "Root", ParentCategoryId = null }
        };

        var tree = CategoryService.BuildTree(categories);

        Assert.Equal(2, tree.Count);
        Assert.Contains(tree, n => n.Name == "Root");
        Assert.Contains(tree, n => n.Name == "Child");
    }

    private static ApplicationDbContext CreateContextMock()
    {
        var mock = new Mock<ApplicationDbContext>(
            new DbContextOptionsBuilder<ApplicationDbContext>().Options);
        mock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return mock.Object;
    }
}
