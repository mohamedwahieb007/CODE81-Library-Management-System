using LibraryManagement.Domain.Constants;
using LibraryManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LibraryManagement.Infrastructure.Identity;

public static class AdminUserSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminUserSeeder));

        await SeedRoleUserAsync(
            userManager,
            logger,
            configuration["Seed:AdminEmail"],
            configuration["Seed:AdminPassword"],
            configuration["Seed:AdminFullName"] ?? "System Administrator",
            AppRoles.Administrator);

        await SeedRoleUserAsync(
            userManager,
            logger,
            configuration["Seed:LibrarianEmail"],
            configuration["Seed:LibrarianPassword"],
            configuration["Seed:LibrarianFullName"] ?? "Library Librarian",
            AppRoles.Librarian);

        await SeedRoleUserAsync(
            userManager,
            logger,
            configuration["Seed:StaffEmail"],
            configuration["Seed:StaffPassword"],
            configuration["Seed:StaffFullName"] ?? "Library Staff",
            AppRoles.Staff);
    }

    private static async Task SeedRoleUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger,
        string? email,
        string? password,
        string fullName,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, role))
            {
                var roleResult = await userManager.AddToRoleAsync(existing, role);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to assign {role} role: {errors}");
                }
            }

            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to seed {role} user: {errors}");
        }

        var addRoleResult = await userManager.AddToRoleAsync(user, role);
        if (!addRoleResult.Succeeded)
        {
            var errors = string.Join("; ", addRoleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign {role} role to seeded user: {errors}");
        }

        logger.LogInformation("Seeded {Role} user for email {Email}.", role, email);
    }
}
