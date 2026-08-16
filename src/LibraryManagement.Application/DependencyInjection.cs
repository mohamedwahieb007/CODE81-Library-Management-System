using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Application;

/// <summary>
/// Application-layer DI registration. Reserved for validators/handlers if added later.
/// Currently empty — repository and service implementations live in Infrastructure.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
