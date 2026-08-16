using LibraryManagement.Application.DTOs.Auth;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;

namespace LibraryManagement.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        var logger = Mock.Of<ILogger<AuthService>>();

        _sut = new AuthService(_userManagerMock.Object, _jwtTokenServiceMock.Object, logger);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndRoles()
    {
        var user = CreateActiveUser();
        var roles = new List<string> { AppRoles.Administrator };
        var expiresAt = DateTime.UtcNow.AddHours(1);

        _userManagerMock.Setup(m => m.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "Admin@12345")).ReturnsAsync(true);
        _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(roles);
        _jwtTokenServiceMock
            .Setup(j => j.GenerateTokenAsync(user))
            .ReturnsAsync(("test-jwt-token", expiresAt));

        var result = await _sut.LoginAsync(new LoginRequest
        {
            Email = user.Email!,
            Password = "Admin@12345"
        });

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("test-jwt-token", result.Data!.Token);
        Assert.Equal(expiresAt, result.Data.ExpiresAt);
        Assert.Equal(user.Id, result.Data.UserId);
        Assert.Contains(AppRoles.Administrator, result.Data.Roles);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ReturnsUnauthorized()
    {
        var user = CreateActiveUser();

        _userManagerMock.Setup(m => m.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "WrongPassword1!")).ReturnsAsync(false);

        var result = await _sut.LoginAsync(new LoginRequest
        {
            Email = user.Email!,
            Password = "WrongPassword1!"
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.Null(result.Data);
        _jwtTokenServiceMock.Verify(j => j.GenerateTokenAsync(It.IsAny<ApplicationUser>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsUnauthorized()
    {
        _userManagerMock
            .Setup(m => m.FindByEmailAsync("missing@library.local"))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.LoginAsync(new LoginRequest
        {
            Email = "missing@library.local",
            Password = "Admin@12345"
        });

        Assert.False(result.Success);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithValidUser_ReturnsProfileAndRoles()
    {
        var user = CreateActiveUser();
        var roles = new List<string> { AppRoles.Administrator, AppRoles.Librarian };

        _userManagerMock.Setup(m => m.FindByIdAsync(user.Id)).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(roles);

        var result = await _sut.GetCurrentUserAsync(user.Id);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(user.Email, result.Data!.Email);
        Assert.Equal(2, result.Data.Roles.Count);
        Assert.Contains(AppRoles.Administrator, result.Data.Roles);
    }

    private static ApplicationUser CreateActiveUser() => new()
    {
        Id = Guid.NewGuid().ToString(),
        Email = "admin@library.local",
        UserName = "admin@library.local",
        FullName = "System Administrator",
        IsActive = true,
        EmailConfirmed = true,
        CreatedAt = DateTime.UtcNow
    };
}
