using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Borrowly.Application.DependencyInjection;

public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailVerificationService, EmailVerificationService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IEquipmentService, EquipmentService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBorrowingService, BorrowingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IChatService, ChatService>();
        return services;
    }
}
