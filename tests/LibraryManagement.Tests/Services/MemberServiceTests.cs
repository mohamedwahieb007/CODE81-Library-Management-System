using LibraryManagement.Application.DTOs.Members;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class MemberServiceTests
{
    private static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_ValidMember_Succeeds()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IGenericRepository<Member>>();
        repo.Setup(r => r.AddAsync(It.IsAny<Member>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<Member, CancellationToken>((m, _) => m.Id = 1);

        var sut = new MemberService(repo.Object, context);
        var result = await sut.CreateAsync(new MemberCreateRequest
        {
            FullName = "Jane Reader",
            Email = "jane@example.com",
            PhoneNumber = "555-0100"
        });

        Assert.True(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Created, result.StatusCode);
        Assert.Equal("Jane Reader", result.Data!.FullName);
        Assert.True(result.Data.IsActive);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        context.Members.Add(new Member
        {
            Id = 1,
            FullName = "Existing",
            Email = "jane@example.com",
            MembershipDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = new Mock<IGenericRepository<Member>>();
        var sut = new MemberService(repo.Object, context);

        var result = await sut.CreateAsync(new MemberCreateRequest
        {
            FullName = "Jane Reader",
            Email = "jane@example.com"
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_MissingMember_ReturnsNotFound()
    {
        await using var context = CreateInMemoryContext();
        var repo = new Mock<IGenericRepository<Member>>();
        repo.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Member?)null);

        var sut = new MemberService(repo.Object, context);
        var result = await sut.UpdateAsync(99, new MemberUpdateRequest
        {
            FullName = "X",
            Email = "x@example.com",
            MembershipDate = DateTime.UtcNow
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_HasBorrowingHistory_ReturnsConflict()
    {
        await using var context = CreateInMemoryContext();
        context.Members.Add(new Member
        {
            Id = 1,
            FullName = "Borrower",
            Email = "b@example.com",
            MembershipDate = DateTime.UtcNow
        });
        context.Books.Add(new Book { Id = 1, Title = "T", ISBN = "9781111111111", PublisherId = 1, CategoryId = 1 });
        context.BorrowingTransactions.Add(new BorrowingTransaction
        {
            BookId = 1,
            MemberId = 1,
            ProcessedByUserId = "user1",
            BorrowDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = Domain.Enums.BorrowingStatus.Returned
        });
        await context.SaveChangesAsync();

        var repo = new Mock<IGenericRepository<Member>>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Member { Id = 1, FullName = "Borrower", Email = "b@example.com", MembershipDate = DateTime.UtcNow });

        var sut = new MemberService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_SafeDelete_Succeeds()
    {
        await using var context = CreateInMemoryContext();
        var member = new Member
        {
            Id = 1,
            FullName = "Safe",
            Email = "safe@example.com",
            MembershipDate = DateTime.UtcNow
        };

        var repo = new Mock<IGenericRepository<Member>>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(member);

        var sut = new MemberService(repo.Object, context);
        var result = await sut.DeleteAsync(1);

        Assert.True(result.Success);
        repo.Verify(r => r.Remove(member), Times.Once);
    }
}
