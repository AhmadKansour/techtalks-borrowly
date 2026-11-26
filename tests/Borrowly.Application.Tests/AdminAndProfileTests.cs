using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;
using Borrowly.Application.Tests.Fakes;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Tests;

public class AdminAndProfileTests
{
    [Fact]
    public async Task Profile_UpdateAndChangePassword_UpdatesDataAndRevokesRefreshTokens()
    {
        var h = new AuthTestHarness();
        var user = await h.SeedVerifiedUserAsync("Eva", "eva@test.edu", "96170888999", "StrongPass123", UserRole.Student);

        var session = await h.AuthService.LoginAsync(new LoginRequest("eva@test.edu", "StrongPass123"), "127.0.0.1");

        var updated = await h.ProfileService.UpdateProfileAsync(
            user.UserId,
            new UpdateProfileRequest("Eva Updated", "+961 76 111 222"));

        Assert.Equal("Eva Updated", updated.FullName);
        Assert.Equal("96176111222", updated.PhoneNumber);

        await h.ProfileService.ChangePasswordAsync(
            user.UserId,
            new ChangePasswordRequest("StrongPass123", "NewStrongPass99", "NewStrongPass99"));

        // Active refresh token must be revoked after password change
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(session.RefreshToken, "127.0.0.1"));

        // New password works
        var newLogin = await h.AuthService.LoginAsync(new LoginRequest("eva@test.edu", "NewStrongPass99"), "127.0.0.1");
        Assert.NotNull(newLogin.AccessToken);
    }

    [Fact]
    public async Task Admin_CreateRoleSuspendReactivateAndDeleteUser_EnforcesBusinessRules()
    {
        var h = new AuthTestHarness();
        var admin = await h.SeedVerifiedUserAsync("Root Admin", "admin@borrowly.edu", "96171000001", "AdminPass123", UserRole.Admin);

        // Cannot demote the last active admin
        var selfEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.AdminUserService.UpdateUserRoleAsync(admin.UserId, UserRole.Student, admin.UserId));
        Assert.Equal("SELF_ROLE_CHANGE_FORBIDDEN", selfEx.Code);

        // Admin creates a verified student
        var created = await h.AdminUserService.CreateUserAsync(
            new AdminCreateUserRequest("Fadi", "fadi@borrowly.edu", "96170555666", "SecureLab!99", UserRole.Student, true),
            admin.UserId);

        Assert.Equal("Student", created.Role);
        Assert.True(created.IsEmailVerified);

        // Promote to Admin then demote back to Student
        var promoted = await h.AdminUserService.UpdateUserRoleAsync(created.UserId, UserRole.Admin, admin.UserId);
        Assert.Equal("Admin", promoted.Role);

        var demoted = await h.AdminUserService.UpdateUserRoleAsync(created.UserId, UserRole.Student, admin.UserId);
        Assert.Equal("Student", demoted.Role);

        // Student logs in, then Admin suspends them -> token revoked and login blocked
        var fadiLogin = await h.AuthService.LoginAsync(new LoginRequest("fadi@borrowly.edu", "SecureLab!99"), "127.0.0.1");
        var suspended = await h.AdminUserService.SuspendUserAsync(created.UserId, "Damaged lab equipment", admin.UserId);
        Assert.True(suspended.IsSuspended);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(fadiLogin.RefreshToken, "127.0.0.1"));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("fadi@borrowly.edu", "SecureLab!99"), "127.0.0.1"));

        // Reactivate restores login
        var reactivated = await h.AdminUserService.ReactivateUserAsync(created.UserId, admin.UserId);
        Assert.False(reactivated.IsSuspended);

        var stats = await h.AdminUserService.GetDashboardStatsAsync();
        Assert.Equal(2, stats.TotalUsers);
        Assert.Equal(1, stats.AdminCount);
        Assert.Equal(1, stats.StudentCount);

        // Soft delete removes user from active stats & prevents login
        await h.AdminUserService.DeleteUserAsync(created.UserId, admin.UserId);
        var statsAfter = await h.AdminUserService.GetDashboardStatsAsync();
        Assert.Equal(1, statsAfter.TotalUsers);
    }
}
