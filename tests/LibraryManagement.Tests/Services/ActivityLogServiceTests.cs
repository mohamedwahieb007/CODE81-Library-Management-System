using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Tests.Services;

public class ActivityLogServiceTests
{
    [Fact]
    public async Task StageLogAsync_PersistsAfterSaveChanges()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var sut = new ActivityLogService(context);

        await sut.StageLogAsync("user1", "Test User", "Borrow", "BorrowingTransaction", "5", "details");
        await context.SaveChangesAsync();

        var log = await context.ActivityLogs.SingleAsync();
        Assert.Equal("user1", log.UserId);
        Assert.Equal("Test User", log.UserName);
        Assert.Equal("Borrow", log.Action);
        Assert.Equal("5", log.EntityId);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsOrderedResults()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        context.ActivityLogs.AddRange(
            new Domain.Entities.ActivityLog { Action = "Old", Timestamp = DateTime.UtcNow.AddHours(-2) },
            new Domain.Entities.ActivityLog { Action = "New", Timestamp = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var sut = new ActivityLogService(context);
        var result = await sut.GetPagedAsync(1, 10);

        Assert.True(result.Success);
        Assert.Equal("New", result.Data!.Items[0].Action);
        Assert.Equal(2, result.Data.TotalRecords);
    }
}
