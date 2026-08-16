using LibraryManagement.Application.DTOs.Users;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace LibraryManagement.Tests.Services;

public class UserServiceTests
{
    private static Mock<UserManager<ApplicationUser>> CreateUserManagerMock()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_ValidUser_SucceedsAndLogsActivity()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();
        var activityLog = new ActivityLogService(context);

        ApplicationUser? createdUser = null;
        userManager.Setup(m => m.FindByEmailAsync("new@library.local")).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), "Password1!"))
            .ReturnsAsync(IdentityResult.Success)
            .Callback<ApplicationUser, string>((u, _) => { u.Id = "user-new"; createdUser = u; });
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), AppRoles.Staff))
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.DeleteAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var sut = new UserService(userManager.Object, activityLog, context);
        var result = await sut.CreateAsync(new UserCreateRequest
        {
            Email = "new@library.local",
            FullName = "New Staff",
            Password = "Password1!",
            Role = AppRoles.Staff
        }, "admin-id", "Admin User");

        Assert.True(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Created, result.StatusCode);
        Assert.Equal(AppRoles.Staff, result.Data!.Role);
        var log = Assert.Single(await context.ActivityLogs.ToListAsync());
        Assert.Equal(ActivityActions.UserCreated, log.Action);
        Assert.Equal("user-new", log.EntityId);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ReturnsConflict()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("exists@library.local"))
            .ReturnsAsync(new ApplicationUser { Id = "1", Email = "exists@library.local" });

        var sut = new UserService(userManager.Object, Mock.Of<IActivityLogService>(), context);
        var result = await sut.CreateAsync(new UserCreateRequest
        {
            Email = "exists@library.local",
            FullName = "X",
            Password = "Password1!",
            Role = AppRoles.Staff
        }, "admin-id", "Admin");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task CreateAsync_InvalidRole_ReturnsBadRequest()
    {
        await using var context = CreateContext();
        var sut = new UserService(CreateUserManagerMock().Object, Mock.Of<IActivityLogService>(), context);

        var result = await sut.CreateAsync(new UserCreateRequest
        {
            Email = "x@library.local",
            FullName = "X",
            Password = "Password1!",
            Role = "InvalidRole"
        }, "admin-id", "Admin");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_RoleChange_LogsRoleChanged()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();
        var activityLog = new Mock<IActivityLogService>();

        var user = new ApplicationUser
        {
            Id = "user-2",
            Email = "staff@library.local",
            FullName = "Staff",
            IsActive = true
        };

        userManager.Setup(m => m.FindByIdAsync("user-2")).ReturnsAsync(user);
        userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { AppRoles.Staff });
        userManager.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.RemoveFromRolesAsync(user, It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(user, AppRoles.Librarian))
            .ReturnsAsync(IdentityResult.Success);

        var sut = new UserService(userManager.Object, activityLog.Object, context);
        var result = await sut.UpdateAsync("user-2", new UserUpdateRequest
        {
            FullName = "Staff",
            IsActive = true,
            Role = AppRoles.Librarian
        }, "admin-id", "Admin");

        Assert.True(result.Success);
        activityLog.Verify(a => a.StageLogAsync(
            "admin-id", "Admin", ActivityActions.RoleChanged, EntityTypes.User,
            "user-2", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_SelfDeactivation_ReturnsConflict()
    {
        await using var context = CreateContext();
        var sut = new UserService(CreateUserManagerMock().Object, Mock.Of<IActivityLogService>(), context);

        var result = await sut.DeactivateAsync("same-id", "same-id", "Self");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
    }

    [Fact]
    public async Task DeactivateAsync_ValidUser_SucceedsAndLogsActivity()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();
        var activityLog = new Mock<IActivityLogService>();

        var user = new ApplicationUser
        {
            Id = "user-3",
            Email = "deactivate@library.local",
            FullName = "To Deactivate",
            IsActive = true
        };

        userManager.Setup(m => m.FindByIdAsync("user-3")).ReturnsAsync(user);
        userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { AppRoles.Staff });
        userManager.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

        var sut = new UserService(userManager.Object, activityLog.Object, context);
        var result = await sut.DeactivateAsync("user-3", "admin-id", "Admin");

        Assert.True(result.Success);
        Assert.False(user.IsActive);
        activityLog.Verify(a => a.StageLogAsync(
            "admin-id", "Admin", ActivityActions.UserDeactivated, EntityTypes.User,
            "user-3", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_MissingUser_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();
        userManager.Setup(m => m.FindByIdAsync("missing")).ReturnsAsync((ApplicationUser?)null);

        var sut = new UserService(userManager.Object, Mock.Of<IActivityLogService>(), context);
        var result = await sut.GetByIdAsync("missing");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task DeactivateAsync_LastActiveAdministrator_ReturnsConflict()
    {
        await using var context = CreateContext();
        var userManager = CreateUserManagerMock();

        var admin = new ApplicationUser
        {
            Id = "admin-1",
            Email = "admin@library.local",
            FullName = "Admin",
            IsActive = true
        };

        context.Users.Add(admin);
        context.Roles.Add(new IdentityRole(AppRoles.Administrator) { Id = "role-admin" });
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = admin.Id, RoleId = "role-admin" });
        await context.SaveChangesAsync();

        userManager.Setup(m => m.FindByIdAsync("admin-1")).ReturnsAsync(admin);
        userManager.Setup(m => m.GetRolesAsync(admin)).ReturnsAsync(new List<string> { AppRoles.Administrator });

        var sut = new UserService(userManager.Object, Mock.Of<IActivityLogService>(), context);
        var result = await sut.DeactivateAsync("admin-1", "other-id", "Other Admin");

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, result.StatusCode);
        Assert.True(admin.IsActive);
    }
}
